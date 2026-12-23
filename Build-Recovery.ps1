param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',
    [string]$DotnetPath,
    [switch]$NoRestore,
    [switch]$DisableAnalyzers
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$solution = Join-Path $root 'HeyClicky-Recovered.sln'

if (-not $DotnetPath) {
    $localSdk = Join-Path $root 'toolchain\dotnet-9.0.319\dotnet.exe'
    if (Test-Path -LiteralPath $localSdk) {
        $DotnetPath = $localSdk
    } else {
        $command = Get-Command dotnet -ErrorAction SilentlyContinue
        if (-not $command) {
            throw 'Install the .NET 9 SDK or pass -DotnetPath with a dotnet.exe path.'
        }
        $DotnetPath = $command.Source
    }
}

if (-not (Test-Path -LiteralPath $DotnetPath)) {
    throw "dotnet executable not found: $DotnetPath"
}

$windowsMcpBuild = Join-Path $root 'verification\Build-FlaUIWindowsMcp.ps1'
& $windowsMcpBuild -DotnetPath $DotnetPath -Configuration $Configuration
if ($LASTEXITCODE -ne 0) {
    throw "FlaUI Windows MCP runtime build failed with exit code $LASTEXITCODE."
}

$buildArguments = @('build', $solution, '--configuration', $Configuration, '-m:1')
if ($NoRestore) { $buildArguments += '--no-restore' }
if ($DisableAnalyzers) { $buildArguments += @('-p:UseSharedCompilation=true', '-p:RunAnalyzers=false') }
& $DotnetPath @buildArguments
if ($LASTEXITCODE -ne 0) {
    throw "Recovered HeyClicky solution build failed with exit code $LASTEXITCODE."
}

$appOutput = Join-Path $root "managed\HeyClicky\bin\$Configuration\net9.0-windows10.0.22621.0\win-x64"
$requiredOutputs = @(
    'HeyClicky.exe',
    'HeyClicky.dll',
    'HeyClicky.runtimeconfig.json',
    'Microsoft.WindowsAppRuntime.dll',
    'Microsoft.WindowsAppRuntime.pri',
    'Microsoft.WindowsAppRuntime.Bootstrap.dll',
    'Microsoft.WindowsAppRuntime.Bootstrap.Net.dll',
    'HeyClicky.pri',
    'HeyClicky.Drawing.pri',
    'Microsoft.UI.pri',
    'Microsoft.UI.Xaml.Controls.pri',
    'Microsoft.Windows.Workloads.pri',
    'Microsoft.ui.xaml.dll',
    'Microsoft.UI.Xaml.Controls.dll',
    'Microsoft.Internal.FrameworkUdk.dll',
    'Microsoft.UI.Windowing.Core.dll'
)
$missingOutputs = @($requiredOutputs | Where-Object { -not (Test-Path -LiteralPath (Join-Path $appOutput $_)) })
if ($missingOutputs.Count -gt 0) {
    throw "Main application output is incomplete. Missing: $($missingOutputs -join ', ')"
}

$agentSPython = Join-Path $appOutput 'AgentSRuntime\Scripts\python.exe'
if (-not (Test-Path -LiteralPath $agentSPython)) {
    throw "Agent S desktop runtime is missing. Create verification\agent-s3-venv first; expected $agentSPython."
}

$windowsMcpExe = Join-Path $appOutput 'WindowsAutomationRuntime\FlaUI.Mcp.exe'
if (-not (Test-Path -LiteralPath $windowsMcpExe)) {
    throw "FlaUI Windows MCP runtime is missing from the app output: $windowsMcpExe"
}

[xml]$applicationManifest = Get-Content -LiteralPath (Join-Path $root 'managed\HeyClicky\app.manifest') -Raw
$activationContextFiles = @($applicationManifest.SelectNodes("//*[local-name()='file']") | ForEach-Object { $_.GetAttribute('name') } | Where-Object { $_ })
$missingActivationContextFiles = @($activationContextFiles | Where-Object { -not (Test-Path -LiteralPath (Join-Path $appOutput $_)) })
if ($missingActivationContextFiles.Count -gt 0) {
    throw "WinUI activation context files are missing from the app output: $($missingActivationContextFiles -join ', ')"
}

Write-Host "Recovered app outputs verified in $appOutput"
Write-Host "Agent S desktop runtime verified: $agentSPython"
Write-Host "FlaUI Windows automation runtime verified: $windowsMcpExe"
Write-Host "WinUI activation context files verified: $($activationContextFiles.Count)"

$hostOutput = Join-Path $appOutput 'ClickyBrowserHost'
$requiredHostOutputs = @(
    'ClickyBrowserHost.exe',
    'ClickyBrowserHost.dll',
    'ClickyBrowserHost.deps.json',
    'ClickyBrowserHost.runtimeconfig.json'
)
$missingHostOutputs = @($requiredHostOutputs | Where-Object { -not (Test-Path -LiteralPath (Join-Path $hostOutput $_)) })
if ($missingHostOutputs.Count -gt 0) {
    throw "Recovered browser host output is incomplete. Missing: $($missingHostOutputs -join ', ')"
}

Write-Host "Recovered browser host outputs verified in $hostOutput"

