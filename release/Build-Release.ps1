$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$stage = Join-Path ([System.IO.Path]::GetTempPath()) ([Guid]::NewGuid().ToString())
$zip = Join-Path $PSScriptRoot 'BuildingMaterialsShop-Windows.zip'
try {
    New-Item -ItemType Directory -Path $stage | Out-Null
    dotnet build (Join-Path $root 'BuildingMaterialsShop/BuildingMaterialsShop.csproj') -c Release -o $stage
    if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
    if (-not (Test-Path (Join-Path $stage 'BuildingMaterialsShop.exe'))) { throw 'Expected executable was not produced.' }
    Copy-Item (Join-Path $root 'db/schema.sql') $stage
    Copy-Item (Join-Path $PSScriptRoot 'Start.cmd') $stage
    Copy-Item (Join-Path $PSScriptRoot 'Start.ps1') $stage
    $newZip = Join-Path ([System.IO.Path]::GetTempPath()) ([Guid]::NewGuid().ToString() + '.zip')
    Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $newZip -Force
    Move-Item $newZip $zip -Force
    Write-Host "Created $zip"
} finally {
    if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
}
