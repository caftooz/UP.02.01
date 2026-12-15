$ErrorActionPreference = 'Stop'
$database = 'BuildingMaterialsShop'
$connection = New-Object System.Data.SqlClient.SqlConnection
$connection.ConnectionString = 'Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=master;Integrated Security=True;Connect Timeout=15;TrustServerCertificate=True'
try {
    $connection.Open()
    $command = $connection.CreateCommand()
    $command.CommandText = "SELECT CASE WHEN DB_ID(N'$database') IS NULL THEN 0 ELSE 1 END"
    $exists = [int]$command.ExecuteScalar()
    $initialize = $exists -eq 0
    if ($exists -eq 1) {
        $connection.ChangeDatabase($database)
        $command.CommandText = "SELECT COUNT(*) FROM sys.tables WHERE schema_id = SCHEMA_ID(N'dbo') AND name IN (N'Categories',N'Manufacturers',N'Suppliers',N'Units',N'Roles',N'OrderStatuses',N'PickupPoints',N'Users',N'Products',N'Orders',N'OrderProducts')"
        $count = [int]$command.ExecuteScalar()
        if ($count -eq 0) { $initialize = $true }
        elseif ($count -ne 11) { throw 'Existing database has an incomplete schema. Check it in SSMS; no data was deleted.' }
    }
    if ($initialize) {
        $connection.ChangeDatabase('master')
        $sql = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'schema.sql') -Raw -Encoding UTF8
        foreach ($batch in [regex]::Split($sql, '(?im)^\s*GO\s*$')) {
            if (-not [string]::IsNullOrWhiteSpace($batch)) {
                $command.CommandText = $batch
                $command.CommandTimeout = 120
                [void]$command.ExecuteNonQuery()
            }
        }
    }
} finally {
    $connection.Dispose()
}
Start-Process -FilePath (Join-Path $PSScriptRoot 'BuildingMaterialsShop.exe') -WorkingDirectory $PSScriptRoot
