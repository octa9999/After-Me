$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
. (Join-Path $root 'Set-AfterMeStorage.ps1') | Out-Null

$configuration = 'Release'
$appPath = Join-Path $root "managed\HeyClicky\bin\$configuration\net9.0-windows10.0.22621.0\win-x64\HeyClicky.exe"
if (-not (Test-Path -LiteralPath $appPath)) {
    throw "The native After Me app has not been built yet: $appPath"
}

Start-Process -FilePath $appPath -WorkingDirectory (Split-Path -Parent $appPath)
Write-Host "Started native After Me from $appPath"
Write-Host "Local app data: $env:HEYCLICKY_DATA_DIR"
