param(
    [Parameter(Mandatory)] [string] $DotnetPath,
    [ValidateSet('Debug', 'Release')] [string] $Configuration = 'Release'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$sourceRoot = Join-Path $PSScriptRoot 'research\FlaUI-MCP-Core'
$expectedRevision = 'f372899044d6b8ca9f466cb07b146bb6ff7be579'
$project = Join-Path $sourceRoot 'src\FlaUI.Mcp\FlaUI.Mcp.csproj'
$output = Join-Path $root 'resources\WindowsAutomationRuntime'

if (-not (Test-Path -LiteralPath $project)) {
    throw "Pinned FlaUI MCP source is missing: $project"
}
$revision = (& git -C $sourceRoot rev-parse HEAD).Trim()
if ($LASTEXITCODE -ne 0 -or $revision -ne $expectedRevision) {
    throw "FlaUI MCP source revision mismatch. Expected $expectedRevision, got $revision"
}

& $DotnetPath publish $project --configuration $Configuration --runtime win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:DebugType=None -p:DebugSymbols=false --output $output
if ($LASTEXITCODE -ne 0) {
    throw "FlaUI MCP publish failed with exit code $LASTEXITCODE."
}

$exe = Join-Path $output 'FlaUI.Mcp.exe'
if (-not (Test-Path -LiteralPath $exe)) {
    throw "FlaUI MCP publish did not produce $exe"
}
$license = Join-Path $sourceRoot 'LICENSE'
if (-not (Test-Path -LiteralPath $license)) {
    throw "FlaUI MCP MIT license is missing: $license"
}
$notice = Join-Path $output 'THIRD_PARTY_NOTICES.txt'
@(
    'Open Clicky Windows UI Automation runtime includes FlaUI MCP Core.',
    "Source: https://github.com/eugman/FlaUI-MCP-Core/tree/$expectedRevision",
    "Inspected revision: $expectedRevision",
    'License: MIT. The upstream license follows.'
) | Set-Content -LiteralPath $notice -Encoding utf8
Add-Content -LiteralPath $notice -Value (Get-Content -LiteralPath $license -Raw) -Encoding utf8
Write-Host "FlaUI MCP runtime ready: $exe (revision $revision)"
