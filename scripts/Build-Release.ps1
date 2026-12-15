$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$stage = Join-Path ([System.IO.Path]::GetTempPath()) ([Guid]::NewGuid().ToString())
$app = Join-Path $stage 'App'
$zip = Join-Path $root 'release/BuildingMaterialsShop-Windows.zip'
$newZip = Join-Path ([System.IO.Path]::GetTempPath()) ([Guid]::NewGuid().ToString() + '.zip')
try {
    New-Item -ItemType Directory -Path $app -Force | Out-Null
    dotnet build (Join-Path $root 'BuildingMaterialsShop/BuildingMaterialsShop.csproj') -c Release -o $app
    if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
    if (-not (Test-Path (Join-Path $app 'BuildingMaterialsShop.exe'))) { throw 'Expected executable was not produced.' }
    Copy-Item (Join-Path $root 'db/schema.sql') $stage
    Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $newZip -Force
    Move-Item $newZip $zip -Force
    Write-Host "Created $zip"
} finally {
    if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
    if (Test-Path $newZip) { Remove-Item $newZip -Force }
}
