# Dot-source this file before builds so tools use E:\After Me instead of C:.
$AfterMeRoot = 'E:\After Me'
$AfterMePaths = @(
  '.tmp', '.dotnet', '.nuget\packages', '.npm-cache', '.pnpm-store',
  '.pip-cache', '.playwright', '.cargo', '.cargo-target', '.logs'
)
foreach ($AfterMeRelativePath in $AfterMePaths) {
  [System.IO.Directory]::CreateDirectory((Join-Path $AfterMeRoot $AfterMeRelativePath)) | Out-Null
}
$env:TEMP = Join-Path $AfterMeRoot '.tmp'
$env:TMP = $env:TEMP
$env:HEYCLICKY_DATA_DIR = Join-Path $AfterMeRoot 'UserData'
$env:DOTNET_CLI_HOME = Join-Path $AfterMeRoot '.dotnet'
$env:NUGET_PACKAGES = Join-Path $AfterMeRoot '.nuget\packages'
$env:npm_config_cache = Join-Path $AfterMeRoot '.npm-cache'
$env:PNPM_STORE_DIR = Join-Path $AfterMeRoot '.pnpm-store'
$env:PIP_CACHE_DIR = Join-Path $AfterMeRoot '.pip-cache'
$env:PLAYWRIGHT_BROWSERS_PATH = Join-Path $AfterMeRoot '.playwright'
$env:CARGO_HOME = Join-Path $AfterMeRoot '.cargo'
$env:CARGO_TARGET_DIR = Join-Path $AfterMeRoot '.cargo-target'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
Write-Output "After Me process storage configured under $AfterMeRoot"
Write-Output "TEMP=$env:TEMP"
Write-Output "NUGET_PACKAGES=$env:NUGET_PACKAGES"
Write-Output "HEYCLICKY_DATA_DIR=$env:HEYCLICKY_DATA_DIR"
