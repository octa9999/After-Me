param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',
    [string]$InstalledRoot = (Join-Path $env:LOCALAPPDATA 'HeyClickyApp\current'),
    [string]$DotnetPath,
    [string]$DataRoot,
    [switch]$NoRestore,
    [switch]$PreserveActiveBrowserHost
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$verificationRoot = Join-Path $root 'verification'
$stageRoot = Join-Path $verificationRoot 'recovered-live-package'
$appOutput = Join-Path $root "managed\HeyClicky\bin\$Configuration\net9.0-windows10.0.22621.0\win-x64"

function Import-HeyClickyLocalProviderEnvironment {
    $providerVariables = @(
        'HEYCLICKY_OPENROUTER_LOCAL',
        'OPENROUTER_API_KEY',
        'HEYCLICKY_OPENROUTER_BASE_URL',
        'HEYCLICKY_OPENROUTER_MODEL',
        'HEYCLICKY_PROVIDER',
        'HEYCLICKY_GROQ_LOCAL',
        'GROQ_API_KEY',
        'HEYCLICKY_GROQ_BASE_URL',
        'HEYCLICKY_GROQ_MODEL',
        'HEYCLICKY_ZAI_LOCAL',
        'ZAI_API_KEY',
        'HEYCLICKY_ZAI_BASE_URL',
        'HEYCLICKY_ZAI_MODEL',
        'HEYCLICKY_MODAL_LOCAL',
        'HEYCLICKY_MODAL_API_KEY',
        'HEYCLICKY_MODAL_BASE_URL',
        'HEYCLICKY_MODAL_MODEL'
    )

    foreach ($name in $providerVariables) {
        $processValue = [Environment]::GetEnvironmentVariable($name, 'Process')
        if (-not [string]::IsNullOrWhiteSpace($processValue)) { continue }

        $userValue = [Environment]::GetEnvironmentVariable($name, 'User')

        if (-not [string]::IsNullOrWhiteSpace($userValue)) {
            [Environment]::SetEnvironmentVariable($name, $userValue, 'Process')
        }
    }
}

function Publish-HeyClickyBrowserLease {
    param(
        [Parameter(Mandatory)] [string] $SourceLease,
        [Parameter(Mandatory)] [string] $SharedBridgeRoot,
        [Parameter(Mandatory)] [int] $ProcessId
    )

    if (-not (Test-Path -LiteralPath $SourceLease -PathType Leaf)) {
        throw "Recovered app browser lease was not found: $SourceLease"
    }

    $null = New-Item -ItemType Directory -Path $SharedBridgeRoot -Force
    $sharedLease = Join-Path $SharedBridgeRoot 'connection.json'
    $stagedLease = Join-Path $SharedBridgeRoot ('.connection-{0}.tmp' -f $ProcessId)
    try {
        Copy-Item -LiteralPath $SourceLease -Destination $stagedLease -Force
        Move-Item -LiteralPath $stagedLease -Destination $sharedLease -Force
    }
    finally {
        Remove-Item -LiteralPath $stagedLease -Force -ErrorAction SilentlyContinue
    }
}

function Sync-RecoveredBrowserHost {
    param(
        [Parameter(Mandatory)] [string] $SourceRoot,
        [Parameter(Mandatory)] [string] $DestinationRoot,
        [Parameter(Mandatory)] [bool] $HostActive,
        [Parameter(Mandatory)] [bool] $PreserveActive
    )

    $sourceFiles = @(Get-ChildItem -LiteralPath $SourceRoot -File -Recurse -Force)
    if ($sourceFiles.Count -eq 0) { throw "Recovered browser host build is empty: $SourceRoot" }
    if ($HostActive -and $PreserveActive) {
        Write-Host 'Recovered browser host is active; preserving its files while updating the app package.'
        return
    }
    $sourceRootFullPath = [IO.Path]::GetFullPath($SourceRoot).TrimEnd([IO.Path]::DirectorySeparatorChar, [IO.Path]::AltDirectorySeparatorChar)
    $sourceRootPrefix = $sourceRootFullPath + [IO.Path]::DirectorySeparatorChar
    $differences = [Collections.Generic.List[string]]::new()
    foreach ($sourceFile in $sourceFiles) {
        $sourceFileFullPath = [IO.Path]::GetFullPath($sourceFile.FullName)
        if (-not $sourceFileFullPath.StartsWith($sourceRootPrefix, [StringComparison]::OrdinalIgnoreCase)) {
            throw "Recovered browser-host file escaped its source directory: $sourceFileFullPath"
        }
        $relativePath = $sourceFileFullPath.Substring($sourceRootPrefix.Length)
        $destinationFile = Join-Path $DestinationRoot $relativePath
        if (-not (Test-Path -LiteralPath $destinationFile -PathType Leaf)) {
            $differences.Add($relativePath)
            continue
        }
        $sourceHash = (Get-FileHash -LiteralPath $sourceFile.FullName -Algorithm SHA256).Hash
        $destinationHash = (Get-FileHash -LiteralPath $destinationFile -Algorithm SHA256).Hash
        if ($sourceHash -ne $destinationHash) { $differences.Add($relativePath) }
    }

    if ($HostActive) {
        if ($differences.Count -gt 0) {
            throw "Recovered browser host is still running and its package differs from the build ($($differences -join ', ')). Close Chrome/Edge using this recovered host, then relaunch."
        }
        Write-Host 'Recovered browser host is active and already matches the build; skipped locked files.'
        return
    }

    $null = New-Item -ItemType Directory -Path $DestinationRoot -Force
    Get-ChildItem -LiteralPath $SourceRoot -Force | Copy-Item -Destination $DestinationRoot -Recurse -Force
}

function Sync-RecoveredResourceDirectory {
    param(
        [Parameter(Mandatory)] [string] $SourceRoot,
        [Parameter(Mandatory)] [string] $DestinationRoot
    )

    if (-not (Test-Path -LiteralPath $SourceRoot -PathType Container)) {
        throw "Recovered resource directory was not found: $SourceRoot"
    }
    $sourceFiles = @(Get-ChildItem -LiteralPath $SourceRoot -File -Recurse -Force)
    if ($sourceFiles.Count -eq 0) { throw "Recovered resource directory is empty: $SourceRoot" }

    $null = New-Item -ItemType Directory -Path $DestinationRoot -Force
    & robocopy $SourceRoot $DestinationRoot /E /COPY:DAT /R:1 /W:1 /NFL /NDL /NJH /NJS /NP
    $robocopyExitCode = $LASTEXITCODE
    if ($robocopyExitCode -ge 8) {
        throw "Could not stage recovered resources from $SourceRoot (robocopy exit $robocopyExitCode)."
    }
}

function Ensure-RecoveredBrowserConnectionConfig {
    param([Parameter(Mandatory)] [string] $DataRoot)

    $null = New-Item -ItemType Directory -Path $DataRoot -Force
    $configPath = Join-Path $DataRoot 'browser-connection.json'
    if (Test-Path -LiteralPath $configPath -PathType Leaf) {
        $config = Get-Content -LiteralPath $configPath -Raw | ConvertFrom-Json
        if ($null -eq $config -or $config.enabled -isnot [bool]) {
            throw "Recovered browser connection settings are invalid: $configPath"
        }
        return $config
    }

    $config = [ordered]@{
        enabled = $true
        hasConnected = $false
        profile = [guid]::NewGuid().ToString('D')
    }
    $config | ConvertTo-Json -Compress | Set-Content -LiteralPath $configPath -Encoding utf8
    return $config
}

$buildArguments = @{ Configuration = $Configuration; DotnetPath = $DotnetPath; NoRestore = $NoRestore }
& (Join-Path $root 'Build-Recovery.ps1') @buildArguments

# Do not replace assemblies that are loaded by an already-running recovered
# process. A repeated launcher invocation should leave that session alone.
$runningRecovered = Get-CimInstance Win32_Process -Filter "Name = 'HeyClicky.exe'" |
    Where-Object { $_.ExecutablePath -eq (Join-Path $stageRoot 'HeyClicky.exe') } |
    Select-Object -First 1
if ($runningRecovered) {
    Write-Host "Recovered HeyClicky is already running (PID $($runningRecovered.ProcessId)) from $stageRoot."
    exit 0
}

if (-not (Test-Path -LiteralPath $stageRoot)) {
    if (-not (Test-Path -LiteralPath $InstalledRoot)) {
        throw "Installed package was not found: $InstalledRoot"
    }
    $null = New-Item -ItemType Directory -Path $stageRoot
    robocopy $InstalledRoot $stageRoot /E /COPY:DAT /R:1 /W:1 /NFL /NDL /NJH /NJS /NP
    if ($LASTEXITCODE -ge 8) {
        throw "Could not stage the installed runtime package (robocopy exit $LASTEXITCODE)."
    }
}

$recoveredAssemblies = @(
    'HeyClicky.exe',
    'HeyClicky.dll',
    'HeyClicky.Core.dll',
    'HeyClicky.Contracts.dll',
    'HeyClicky.Agents.dll',
    'HeyClicky.Drawing.dll',
    'HeyClicky.Drawing3D.dll',
    'HeyClicky.Platform.dll'
)

# The extension can keep the native host alive after the app closes. Preflight
# its package before copying any app assemblies so a locked, changed host fails
# clearly without leaving a half-updated stage directory.
$hostSource = Join-Path $appOutput 'ClickyBrowserHost'
$hostDestination = Join-Path $stageRoot 'ClickyBrowserHost'
$hostDestinationRoot = [IO.Path]::GetFullPath($hostDestination).TrimEnd([IO.Path]::DirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
$activeHosts = @(Get-CimInstance Win32_Process | Where-Object {
    $_.ExecutablePath -and $_.ExecutablePath.StartsWith($hostDestinationRoot, [StringComparison]::OrdinalIgnoreCase)
})
Sync-RecoveredBrowserHost -SourceRoot $hostSource -DestinationRoot $hostDestination -HostActive ($activeHosts.Count -gt 0) -PreserveActive ([bool]$PreserveActiveBrowserHost)

foreach ($name in $recoveredAssemblies) {
    $source = Join-Path $appOutput $name
    if (-not (Test-Path -LiteralPath $source)) {
        throw "Build output is missing $name"
    }
    Copy-Item -LiteralPath $source -Destination (Join-Path $stageRoot $name) -Force
}

# Agent S is loaded as bundled Python source and a local venv by the desktop
# dispatcher. Keep both beside the staged app so tasks work after installation.
Sync-RecoveredResourceDirectory `
    -SourceRoot (Join-Path $appOutput 'BundledResources') `
    -DestinationRoot (Join-Path $stageRoot 'BundledResources')
Sync-RecoveredResourceDirectory `
    -SourceRoot (Join-Path $appOutput 'AgentSRuntime') `
    -DestinationRoot (Join-Path $stageRoot 'AgentSRuntime')
Sync-RecoveredResourceDirectory `
    -SourceRoot (Join-Path $appOutput 'WindowsAutomationRuntime') `
    -DestinationRoot (Join-Path $stageRoot 'WindowsAutomationRuntime')

# Keep the recovered extension under test aligned with its source checkout.
# The installed baseline remains untouched; only the isolated recovered package
# receives this extension folder.
$extensionSource = Join-Path $root 'resources\ClickyBrowserExtension'
$extensionDestination = Join-Path $stageRoot 'ClickyBrowserExtension'
if (-not (Test-Path -LiteralPath (Join-Path $extensionSource 'manifest.json'))) {
    throw "Recovered browser extension source is missing: $extensionSource"
}
$null = New-Item -ItemType Directory -Path $extensionDestination -Force
Get-ChildItem -LiteralPath $extensionSource -Force | Copy-Item -Destination $extensionDestination -Recurse -Force

if ([string]::IsNullOrWhiteSpace($DataRoot)) {
    $dataRoot = Join-Path $verificationRoot 'recovered-live-data'
} else {
    $dataRoot = [IO.Path]::GetFullPath($DataRoot)
}
$null = New-Item -ItemType Directory -Path $dataRoot -Force
$browserConnection = Ensure-RecoveredBrowserConnectionConfig -DataRoot $dataRoot
$env:HEYCLICKY_DATA_DIR = $dataRoot
$env:HEYCLICKY_INSTANCE_ID = 'HeyClicky-Recovered'
Remove-Item Env:HEYCLICKY_OFFSCREEN -ErrorAction SilentlyContinue

Import-HeyClickyLocalProviderEnvironment
$appStartedAt = [DateTime]::UtcNow
$process = Start-Process -FilePath (Join-Path $stageRoot 'HeyClicky.exe') -WorkingDirectory $stageRoot -PassThru
Write-Host "Started recovered HeyClicky from $stageRoot (PID $($process.Id)); isolated data: $dataRoot"

if ($browserConnection.enabled) {
    # Chrome launches the native messaging host as a separate process, so it
    # does not inherit HEYCLICKY_DATA_DIR. Mirror the fresh app lease as soon
    # as the in-process browser bridge publishes it.
    $sourceLease = Join-Path $dataRoot 'BrowserBridge\connection.json'
    $sharedBridgeRoot = Join-Path $env:LOCALAPPDATA 'HeyClicky\BrowserBridge'
    $leaseDeadline = [DateTime]::UtcNow.AddSeconds(30)
    while ([DateTime]::UtcNow -lt $leaseDeadline) {
        if ($process.HasExited) { throw "Recovered HeyClicky exited during startup (code $($process.ExitCode))." }
        if ((Test-Path -LiteralPath $sourceLease -PathType Leaf) -and
            (Get-Item -LiteralPath $sourceLease).LastWriteTimeUtc -ge $appStartedAt) {
            Publish-HeyClickyBrowserLease -SourceLease $sourceLease -SharedBridgeRoot $sharedBridgeRoot -ProcessId $process.Id
            Write-Host 'Published the fresh browser bridge lease for Chrome native messaging.'
            break
        }
        Start-Sleep -Milliseconds 250
    }
    if (-not (Test-Path -LiteralPath $sourceLease -PathType Leaf) -or
        (Get-Item -LiteralPath $sourceLease).LastWriteTimeUtc -lt $appStartedAt) {
        throw 'Recovered HeyClicky did not publish a fresh Chrome connection lease within 30 seconds.'
    }
} else {
    Write-Host 'Browser connection is disabled in app settings; skipped Chrome lease publishing.'
}

# Robocopy uses exit codes 0-7 for successful copies. Clear its successful
# status before returning so callers do not mistake it for a failed launcher.
$global:LASTEXITCODE = 0

