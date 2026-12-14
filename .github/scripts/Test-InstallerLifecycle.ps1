[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string]$InstallerPath,

    [Parameter(Mandatory)]
    [ValidatePattern('^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)$')]
    [string]$ExpectedVersion,
    [string]$BaselineInstallerPath,
    [string]$BaselineVersion
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

if (-not $IsWindows) {
    throw 'The installer lifecycle canary requires Windows.'
}
if ($env:GITHUB_ACTIONS -cne 'true' -or $env:CI -cne 'true') {
    throw 'The installer lifecycle canary runs only in GitHub Actions CI.'
}
if (-not [Console]::IsInputRedirected -or [Console]::ReadLine() -cne 'run') {
    throw 'The lifecycle supervisor must contain the worker before setup starts.'
}
. (Join-Path $PSScriptRoot 'InstallerLifecycleStages.ps1')

$installer = (Resolve-Path -LiteralPath $InstallerPath -ErrorAction Stop).Path
if (-not (Test-Path -LiteralPath $installer -PathType Leaf)) {
    throw 'The installer lifecycle canary requires an existing installer file.'
}
if ([string]::IsNullOrWhiteSpace($BaselineInstallerPath) -ne
    [string]::IsNullOrWhiteSpace($BaselineVersion)) {
    throw 'The published upgrade installer and version must be supplied together.'
}
$initialInstaller = $installer
$initialVersion = $ExpectedVersion
if ($BaselineInstallerPath) {
    if ($BaselineVersion -cnotmatch '\A(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\z' -or
        [version]$BaselineVersion -ge [version]$ExpectedVersion) {
        throw 'The baseline version must precede the candidate version.'
    }
    $initialInstaller = (Resolve-Path -LiteralPath $BaselineInstallerPath -ErrorAction Stop).Path
    $initialVersion = $BaselineVersion
}

if ([string]::IsNullOrWhiteSpace($env:RUNNER_TEMP) -or
    -not (Test-Path -LiteralPath $env:RUNNER_TEMP -PathType Container)) {
    throw 'The installer lifecycle canary runs only on an ephemeral GitHub Actions runner.'
}

$runnerTemp = [System.IO.Path]::GetFullPath($env:RUNNER_TEMP)
$canaryRoot = [System.IO.Path]::GetFullPath((Join-Path $runnerTemp (
    'wisp-installer-lifecycle-' + [guid]::NewGuid().ToString('N'))))
$runnerPrefix = $runnerTemp.TrimEnd(
    [System.IO.Path]::DirectorySeparatorChar,
    [System.IO.Path]::AltDirectorySeparatorChar) + [System.IO.Path]::DirectorySeparatorChar
if (-not $canaryRoot.StartsWith($runnerPrefix, [System.StringComparison]::OrdinalIgnoreCase)) {
    throw 'The installer lifecycle directory escaped RUNNER_TEMP.'
}

$installDirectory = Join-Path $canaryRoot 'app'
$localApplicationData = [Environment]::GetFolderPath(
    [Environment+SpecialFolder]::LocalApplicationData)
if ([string]::IsNullOrWhiteSpace($localApplicationData) -or
    -not [System.IO.Path]::IsPathFullyQualified($localApplicationData)) {
    throw 'The local application-data directory is unavailable for the installer lifecycle canary.'
}
$stateDirectory = Join-Path $localApplicationData 'Wisp'
$setupMarker = Join-Path $stateDirectory 'setup-required'
$settingsPath = Join-Path $stateDirectory 'settings.json'
$uninstallKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\{A8FC0D58-11E3-4B25-B78D-3B98E9855473}_is1'
$ownsCanaryState = $false
$settingsSentinel = [ordered]@{
    SettingsRevision = 7
    UdpPort = 5500
    StartWithWindows = $false
    StartWithForza = $false
    HasCompletedSetup = $true
    SetupCompletion = [ordered]@{
        Version = 1
        CompletedAtUtc = '2026-08-31T00:00:00+00:00'
        ValidatedUdpPort = 5500
        ValidatedPackets = 12
        MovingPackets = 3
        ValidatedElapsedMilliseconds = 500
        DataOutConfirmed = $true
        DisplayModeConfirmed = $true
        StockHudConfirmed = $true
    }
} | ConvertTo-Json -Depth 4
$versionPadding = [char[]]@([char]0, [char]' ')

function Get-InstallerLogStages {
    param([string]$LogPath)

    $stream = $null
    try {
        # Only inspect a bounded tail. Native logs can contain private paths and names;
        # neither their contents nor read exceptions may reach the workflow output.
        $stream = [System.IO.File]::Open($LogPath, [System.IO.FileMode]::Open,
            [System.IO.FileAccess]::Read,
            [System.IO.FileShare]::ReadWrite -bor [System.IO.FileShare]::Delete)
        $header = [byte[]]::new(3)
        $headerLength = $stream.Read($header, 0, $header.Length)
        $encoding = [System.Text.Encoding]::UTF8
        if ($headerLength -ge 2 -and $header[0] -eq 255 -and $header[1] -eq 254) {
            $encoding = [System.Text.Encoding]::Unicode
        }
        $offset = [Math]::Max(0, $stream.Length - 65536)
        if ($encoding.CodePage -eq 1200) {
            $offset -= $offset % 2
        }
        [void]$stream.Seek($offset, [System.IO.SeekOrigin]::Begin)
        $buffer = [byte[]]::new(65536)
        $count = $stream.Read($buffer, 0, $buffer.Length)
        $tail = $encoding.GetString($buffer, 0, $count)
        if ($offset -gt 0) {
            $firstNewline = $tail.IndexOf("`n")
            if ($firstNewline -lt 0) { return }
            $tail = $tail.Substring($firstNewline + 1)
        }
        $lastNewline = $tail.LastIndexOf("`n")
        if ($lastNewline -lt 0) { return }
        $tail = $tail.Substring(0, $lastNewline + 1)
    }
    catch {
        return
    }
    finally {
        if ($null -ne $stream) { $stream.Dispose() }
    }

    # Best-effort whitelist for CI's pinned Inno Setup 6.7.1, not a success check.
    # Source: jrsoftware/issrc tag is-6_7_1, Setup.WizardForm/MainFunc/Install.pas.
    foreach ($line in ($tail -split "`r?`n")) {
        if ($line -cnotmatch '^\uFEFF?[0-9]{4}-[0-9]{2}-[0-9]{2} [0-9]{2}:[0-9]{2}:[0-9]{2}\.[0-9]{3}[ \t]+(?<Message>.+)$') {
            continue
        }
        switch -CaseSensitive -Regex ($matches.Message) {
            '^Found a file to register with RestartManager: .+$' { 'restart-manager-registering-files'; break }
            '^Found [0-9]+ files to register with RestartManager\.$' { 'restart-manager-resources-ready'; break }
            '^Calling RestartManager''s RmGetList\.$' { 'restart-manager-query-started'; break }
            '^RmGetList finished successfully\.$' { 'restart-manager-query-completed'; break }
            '^RmGetList failed\.$' { 'restart-manager-query-failed'; break }
            '^RestartManager found no applications using one of our files\.$' { 'restart-manager-no-applications'; break }
            '^RestartManager found an application using one of our files: Wisp$' { 'restart-manager-application-wisp'; break }
            '^RestartManager found an application using one of our files: Wisp Update Helper$' { 'restart-manager-application-wisp-updater'; break }
            '^RestartManager found an application using one of our files: .+$' { 'restart-manager-application-found'; break }
            '^Starting the installation process\.$' { 'installation-started'; break }
            '^Installation process succeeded\.$' { 'installation-succeeded'; break }
            '^Deinitializing Setup\.$' { 'setup-deinitializing'; break }
        }
    }
}

function Write-InstallerLifecycleMarker {
    param(
        [string]$Label,
        [string]$Stage,
        [System.Diagnostics.Stopwatch]$Timer
    )

    if ($Label -cnotmatch "\A$installerStageLabels\z" -or $Stage -cnotmatch "\A$installerStages\z") {
        return
    }
    $message = "{0} {1}. utc={2:o} elapsed_ms={3}" -f
        $Label, $Stage, [DateTime]::UtcNow, $Timer.ElapsedMilliseconds
    Write-Host $message
    if (-not [string]::IsNullOrWhiteSpace($env:WISP_INSTALLER_STAGE_LOG)) {
        try {
            if (-not [System.IO.Path]::IsPathFullyQualified($env:WISP_INSTALLER_STAGE_LOG)) {
                throw 'The stage evidence path must be absolute.'
            }
            [System.IO.File]::AppendAllText($env:WISP_INSTALLER_STAGE_LOG,
                $message + [Environment]::NewLine, [System.Text.UTF8Encoding]::new($false))
        }
        catch {
            Write-Warning 'Could not persist installer lifecycle stage evidence.'
        }
    }
}

function Write-InstallerLifecycleFailure {
    param($Failure)

    try {
        $line = if ($null -ne $Failure.InvocationInfo) { $Failure.InvocationInfo.ScriptLineNumber } else { 0 }
        $message = 'Installer lifecycle failure: type={0}; line={1}' -f $Failure.Exception.GetType().Name, $line
        $resultPath = Join-Path $stateDirectory 'update-result.json'
        if (Test-Path -LiteralPath $resultPath -PathType Leaf) {
            try {
                $result = Get-Content -LiteralPath $resultPath -Raw | ConvertFrom-Json
                if ($result.state -cin @('failed', 'installed') -and
                    $result.errorCode -cmatch '\A(?:UPDATE_[A-Z0-9_]{1,80})?\z') {
                    $message += '; updater_state={0}; updater_error={1}' -f $result.state, $result.errorCode
                }
            }
            catch { }
        }
        if (-not [string]::IsNullOrWhiteSpace($env:WISP_INSTALLER_STAGE_LOG)) {
            [IO.File]::AppendAllText($env:WISP_INSTALLER_STAGE_LOG, $message + [Environment]::NewLine,
                [Text.UTF8Encoding]::new($false))
        }
    }
    catch { Write-Warning 'Could not persist installer lifecycle failure evidence.' }
}

function New-InstallerProcess {
    param(
        [string]$Path,
        [string[]]$Arguments
    )

    $process = [System.Diagnostics.Process]::new()
    $process.StartInfo.FileName = $Path
    # Launch the executable directly, avoiding desktop Start-Process's ShellExecute path.
    # Preserve the existing, explicitly quoted Inno command line and working directory.
    $process.StartInfo.UseShellExecute = $false
    $process.StartInfo.Arguments = [string]::Join(' ', $Arguments)
    $process.StartInfo.WorkingDirectory = (Get-Location).ProviderPath
    return $process
}

function Write-InstallerLogStages {
    param(
        [string]$LogPath,
        [string]$Label,
        [System.Diagnostics.Stopwatch]$Timer,
        [System.Collections.Generic.HashSet[string]]$ObservedStages
    )

    foreach ($stage in (Get-InstallerLogStages $LogPath)) {
        if ($ObservedStages.Add($stage)) {
            Write-InstallerLifecycleMarker $Label "native stage observed: $stage" $Timer
        }
    }
}

function Wait-InstallerProcessExit {
    param(
        $Process,
        [string]$LogPath,
        [string]$Label,
        [System.Diagnostics.Stopwatch]$OperationTimer,
        [int]$TimeoutSeconds
    )

    $observedStages = [System.Collections.Generic.HashSet[string]]::new()
    while ($OperationTimer.ElapsedMilliseconds -lt $TimeoutSeconds * 1000) {
        Write-InstallerLogStages $LogPath $Label $OperationTimer $observedStages
        # Launch and diagnostics consume the same deadline; no slice resets it.
        $remaining = [Math]::Max(0, $TimeoutSeconds * 1000 - $OperationTimer.ElapsedMilliseconds)
        if ($Process.WaitForExit([int][Math]::Min(1000, $remaining))) {
            Write-InstallerLogStages $LogPath $Label $OperationTimer $observedStages
            return $true
        }
    }
    return $Process.WaitForExit(0)
}

function Invoke-CheckedProcess {
    param(
        [string]$Path,
        [string[]]$Arguments,
        [string]$Label,
        [string]$LogPath,
        [int]$TimeoutSeconds = 180
    )

    $operationTimer = [System.Diagnostics.Stopwatch]::StartNew()
    Write-InstallerLifecycleMarker $Label 'started' $operationTimer
    $process = New-InstallerProcess $Path $Arguments
    try {
        try { $started = $process.Start() }
        catch { throw "$Label launch failed." }
        if (-not $started) { throw "$Label launch failed." }
        Write-InstallerLifecycleMarker $Label 'launch returned' $operationTimer
        Write-InstallerLifecycleMarker $Label 'before process wait' $operationTimer
        if (-not (Wait-InstallerProcessExit $process $LogPath $Label $operationTimer $TimeoutSeconds)) {
            Write-Warning "$Label exceeded its $TimeoutSeconds-second timeout; terminating its process tree."
            $process.Kill($true)
            if (-not $process.WaitForExit(10000)) {
                Write-Warning "$Label did not terminate after it was stopped."
            }
            throw "$Label exceeded its $TimeoutSeconds-second timeout."
        }
        if ($process.ExitCode -ne 0) {
            throw "$Label failed with exit code $($process.ExitCode)."
        }
        Write-InstallerLifecycleMarker $Label 'completed' $operationTimer
    }
    finally {
        $process.Dispose()
    }
}

function Assert-InstalledExecutable {
    param(
        [string]$Path,
        [string]$ExpectedDescription,
        [string]$Version = $ExpectedVersion
    )

    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) {
        throw "The installed file is missing: $([System.IO.Path]::GetFileName($Path))"
    }

    $identity = [System.Diagnostics.FileVersionInfo]::GetVersionInfo($Path)
    $fileVersion = $identity.FileVersion?.TrimEnd($versionPadding)
    $productVersion = $identity.ProductVersion?.TrimEnd($versionPadding)
    $productName = $identity.ProductName?.TrimEnd($versionPadding)
    $description = $identity.FileDescription?.TrimEnd($versionPadding)
    if ($fileVersion -cne "$Version.0" -or
        $productVersion -cne $Version -or
        $productName -cne 'Wisp' -or
        $description -cne $ExpectedDescription) {
        throw "The installed identity is invalid: $([System.IO.Path]::GetFileName($Path))"
    }
}

function Assert-RegisteredInstallation {
    param([string]$Version = $ExpectedVersion)
    if (-not (Test-Path -LiteralPath $uninstallKey)) {
        throw 'The installer did not create its current-user uninstall registration.'
    }

    $registration = Get-ItemProperty -LiteralPath $uninstallKey
    $registeredLocation = [System.IO.Path]::GetFullPath(
        ([string]$registration.InstallLocation).TrimEnd(
            [System.IO.Path]::DirectorySeparatorChar,
            [System.IO.Path]::AltDirectorySeparatorChar))
    if ([string]$registration.DisplayVersion -cne $Version -or
        -not $registeredLocation.Equals(
            [System.IO.Path]::GetFullPath($installDirectory),
            [System.StringComparison]::OrdinalIgnoreCase)) {
        throw 'The current-user uninstall registration does not match the canary installation.'
    }
}

function Invoke-IsolatedCanaryApplication {
    param([string]$ApplicationPath, [scriptblock]$Action)

    # Keep the real release binary offline while exercising first-run setup.
    # Scope the rule to this disposable installation, never the runner's network.
    $application = [System.IO.Path]::GetFullPath($ApplicationPath)
    if (-not [System.IO.Path]::IsPathFullyQualified($ApplicationPath) -or
        [System.IO.Path]::GetFileName($application) -cne 'Wisp.exe' -or
        -not (Test-Path -LiteralPath $application -PathType Leaf)) {
        throw 'The canary requires its installed Wisp executable.'
    }
    $profiles = @(Get-NetFirewallProfile -PolicyStore ActiveStore -ErrorAction Stop)
    if ((Get-Service -Name MpsSvc -ErrorAction Stop).Status -ne 'Running' -or
        $profiles.Count -ne 3 -or
        @($profiles | Where-Object { [string]$_.Enabled -ne 'True' }).Count -ne 0) {
        throw 'The canary requires an active firewall before launching Wisp.'
    }

    $ruleName = 'Wisp-Installer-Canary-' + [guid]::NewGuid().ToString('N')
    try {
        New-NetFirewallRule -Name $ruleName -DisplayName $ruleName `
            -Direction Outbound -Action Block -Enabled True -Profile Any `
            -Program $application -PolicyStore PersistentStore -ErrorAction Stop | Out-Null
        $rules = @(Get-NetFirewallRule -Name $ruleName -PolicyStore ActiveStore -ErrorAction Stop)
        if ($rules.Count -ne 1 -or [string]$rules[0].Enabled -ne 'True' -or
            [string]$rules[0].Direction -ne 'Outbound' -or [string]$rules[0].Action -ne 'Block' -or
            [string]$rules[0].Profile -ne 'Any') {
            throw 'The canary outbound block is not active.'
        }
        # ActiveStore reports each profile: 1 is enforced; 5 is an inactive profile.
        $enforcement = @($rules[0].CimInstanceProperties['EnforcementStatus'].Value)
        if ($enforcement -notcontains 1 -or
            @($enforcement | Where-Object { $_ -notin @(1, 5) }).Count -ne 0) {
            throw 'The canary outbound block is not enforced on active profiles.'
        }
        $filters = @($rules[0] | Get-NetFirewallApplicationFilter -ErrorAction Stop)
        if ($filters.Count -ne 1 -or
            -not [string]::Equals($filters[0].Program, $application, [StringComparison]::OrdinalIgnoreCase)) {
            throw 'The canary outbound block targets the wrong executable.'
        }
        Write-Output 'Verified outbound isolation for the installed canary.'
        & $Action
    }
    finally {
        Get-NetFirewallRule -Name $ruleName -PolicyStore PersistentStore -ErrorAction SilentlyContinue |
            Remove-NetFirewallRule -ErrorAction Stop
    }
}

function Assert-CanaryWindowStable {
    param($Process)

    # A window can appear while startup is still in progress. Exercise the same
    # window through the startup interval before closing it or handing it off.
    $handle = $Process.MainWindowHandle
    $title = $Process.MainWindowTitle
    if ($handle -eq [IntPtr]::Zero) { throw 'The canary window disappeared during startup.' }
    for ($second = 0; $second -lt 15; $second++) {
        if ($Process.WaitForExit(1000)) { throw 'Wisp exited during the startup check.' }
        $Process.Refresh()
        if ($Process.HasExited -or $Process.MainWindowHandle -ne $handle -or
            $Process.MainWindowTitle -cne $title -or -not $Process.Responding) {
            throw 'The canary window did not stay open and responsive during startup.'
        }
    }
}

function Assert-FirstRunSetupLaunch {
    param([string]$ApplicationPath)

    $operationTimer = [System.Diagnostics.Stopwatch]::StartNew()
    Write-InstallerLifecycleMarker 'First-run Wisp Setup' 'started' $operationTimer
    $process = New-InstallerProcess $ApplicationPath @()
    $started = $false
    try {
        try { $started = $process.Start() }
        catch { throw 'The installed application could not be started.' }
        if (-not $started) { throw 'The installed application could not be started.' }
        Write-InstallerLifecycleMarker 'First-run Wisp Setup' 'launch returned' $operationTimer
        $setupWindowFound = $false
        while (-not $process.HasExited -and $operationTimer.ElapsedMilliseconds -lt 30000) {
            $process.Refresh()
            if ($process.MainWindowHandle -ne [IntPtr]::Zero -and
                $process.MainWindowTitle -ceq 'Wisp Setup') {
                $setupWindowFound = $true
                break
            }
            Start-Sleep -Milliseconds 200
        }

        if (-not $setupWindowFound) {
            if ($process.HasExited) {
                throw "The installed application exited before showing Wisp Setup (exit code $($process.ExitCode))."
            }
            throw 'The installed application did not show Wisp Setup before the deadline.'
        }

        Write-InstallerLifecycleMarker 'First-run Wisp Setup' 'window detected' $operationTimer
        Assert-CanaryWindowStable $process
        Write-InstallerLifecycleMarker 'First-run Wisp Setup' 'window stable' $operationTimer
        if (-not $process.CloseMainWindow()) {
            throw 'The Wisp Setup window did not accept a bounded close request.'
        }
        Write-InstallerLifecycleMarker 'First-run Wisp Setup' 'close requested' $operationTimer
        if (-not $process.WaitForExit(10000)) {
            throw 'The installed application did not exit after its setup window closed.'
        }
        if ($process.ExitCode -ne 0) {
            throw "The installed application returned exit code $($process.ExitCode) after closing Wisp Setup."
        }
        Write-InstallerLifecycleMarker 'First-run Wisp Setup' 'completed' $operationTimer
    }
    finally {
        if ($started -and -not $process.HasExited) {
            $process.Kill($true)
            if (-not $process.WaitForExit(10000)) {
                Write-Warning 'The installer canary had to abandon a Wisp process that did not terminate.'
            }
        }
        $process.Dispose()
    }
}

function Wait-CanaryExecutableRelease {
    param([string]$ApplicationPath, [ValidateRange(1, 10)][int]$TimeoutSeconds = 10)

    # On Windows 11 the first launch can leave Wisp.exe in use after the process
    # exits. Probe the existing file without changing it or starting Setup again.
    $timer = [Diagnostics.Stopwatch]::StartNew()
    $waiting = $false
    while ($timer.ElapsedMilliseconds -lt $TimeoutSeconds * 1000) {
        try {
            [IO.File]::Open($ApplicationPath, [IO.FileMode]::Open,
                [IO.FileAccess]::ReadWrite, [IO.FileShare]::None).Dispose()
            Write-InstallerLifecycleMarker 'Wisp executable release' 'completed' $timer
            return
        }
        catch [IO.IOException] {
            # Only ERROR_SHARING_VIOLATION is transient in this check.
            if ($_.Exception.GetBaseException().HResult -ne 0x80070020) { throw }
            if (-not $waiting) {
                Write-InstallerLifecycleMarker 'Wisp executable release' 'started' $timer
                $waiting = $true
            }
            $remaining = $TimeoutSeconds * 1000 - $timer.ElapsedMilliseconds
            if ($remaining -gt 0) { Start-Sleep -Milliseconds ([Math]::Min(100, $remaining)) }
        }
    }
    throw 'Windows still has the installed Wisp executable open after process exit.'
}

function Assert-CanarySavedSettings {
    $preserved = Get-Content -LiteralPath $settingsPath -Raw | ConvertFrom-Json
    if ($preserved.UdpPort -ne 5500 -or $preserved.HasCompletedSetup -ne $true -or
        $preserved.StartWithForza -ne $false -or $preserved.SetupCompletion.ValidatedUdpPort -ne 5500) {
        throw 'The published-version upgrade did not retain the completed setup and settings.'
    }
}

function Wait-CanaryMainWindow {
    param($Process)

    $deadline = [DateTime]::UtcNow.AddSeconds(30)
    while (-not $Process.HasExited -and [DateTime]::UtcNow -lt $deadline) {
        $Process.Refresh()
        if ($Process.MainWindowHandle -ne 0 -and $Process.MainWindowTitle -ceq 'Wisp') { return }
        Start-Sleep -Milliseconds 200
    }
    throw 'The published application did not open its main window for the update handoff.'
}

function Complete-CanaryParentHandoff {
    param($Parent, $Ready)

    if (-not $Ready.WaitOne(30000)) {
        throw 'The published updater did not signal a verified handoff.'
    }
    if ($Parent.HasExited -or -not $Parent.CloseMainWindow() -or
        -not $Parent.WaitForExit(10000) -or $Parent.ExitCode -ne 0) {
        throw 'The published application did not close cleanly after the verified handoff.'
    }
}

function Invoke-PublishedUpgrade {
    param([string]$InstallerPath, [string]$ApplicationPath, [string]$SourceVersion)

    $timer = [Diagnostics.Stopwatch]::StartNew()
    Write-InstallerLifecycleMarker 'Published upgrade canary' 'started' $timer
    $attempt = Join-Path $stateDirectory "Updates/$ExpectedVersion/upgrade attempt $([guid]::NewGuid().ToString('N'))"
    [void][IO.Directory]::CreateDirectory($attempt)
    $stagedInstaller = Join-Path $attempt "Wisp-Setup-$ExpectedVersion.exe"
    $stagedHelper = Join-Path $attempt 'Wisp.Updater.exe'
    Copy-Item -LiteralPath $InstallerPath -Destination $stagedInstaller
    Copy-Item -LiteralPath (Join-Path $installDirectory 'Wisp.Updater.exe') -Destination $stagedHelper
    $hash = (Get-FileHash -LiteralPath $stagedInstaller -Algorithm SHA256).Hash.ToLowerInvariant()
    $eventName = 'Local\Wisp.Update.Ready.' + [Convert]::ToHexString(
        [Security.Cryptography.RandomNumberGenerator]::GetBytes(32)).ToLowerInvariant()
    $ready = [Threading.EventWaitHandle]::new($false, [Threading.EventResetMode]::ManualReset, $eventName)
    $requestPath = Join-Path $attempt 'request.json'
    $request = [ordered]@{
        stagedInstallerPath = $stagedInstaller; targetVersion = $ExpectedVersion
        sourceVersion = $SourceVersion; parentProcessId = 0
        appExecutablePath = $ApplicationPath; expectedSha256 = ('0' * 64)
        expectedSizeBytes = (Get-Item -LiteralPath $stagedInstaller).Length
        readyEventName = $eventName
    }
    $preservedFiles = @{}
    foreach ($name in @('Profiles', 'Runs', 'Tunes', 'Clips')) {
        $directory = Join-Path $stateDirectory $name
        [void][IO.Directory]::CreateDirectory($directory)
        $file = Join-Path $directory '.upgrade-preservation'
        [IO.File]::WriteAllBytes($file, [Security.Cryptography.RandomNumberGenerator]::GetBytes(64))
        $preservedFiles[$file] = (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash
    }
    $helper = $null
    $helperStarted = $false
    $parent = New-InstallerProcess $ApplicationPath @()
    $parentStarted = $false
    try {
        Write-InstallerLifecycleMarker 'Published upgrade canary' 'parent launch started' $timer
        $parentStarted = $parent.Start()
        if (-not $parentStarted) { throw 'The published application could not start for the update handoff.' }
        Write-InstallerLifecycleMarker 'Published upgrade canary' 'parent launch returned' $timer
        Wait-CanaryMainWindow $parent
        Write-InstallerLifecycleMarker 'Published upgrade canary' 'parent window detected' $timer
        Assert-CanaryWindowStable $parent
        Write-InstallerLifecycleMarker 'Published upgrade canary' 'parent window stable' $timer
        $request.parentProcessId = $parent.Id
        [IO.File]::WriteAllText($requestPath, ($request | ConvertTo-Json), [Text.UTF8Encoding]::new($false))
        $helper = New-InstallerProcess $stagedHelper @('--apply', "`"$requestPath`"")
        Write-InstallerLifecycleMarker 'Published upgrade canary' 'digest check started' $timer
        $helperStarted = $helper.Start()
        if (-not $helperStarted -or -not $helper.WaitForExit(30000) -or $helper.ExitCode -ne 4) {
            throw 'The published updater did not reject an incorrect installer digest.'
        }
        $result = Get-Content -LiteralPath (Join-Path $stateDirectory 'update-result.json') -Raw | ConvertFrom-Json
        if ($parent.HasExited -or $ready.WaitOne(0) -or $result.state -cne 'failed' -or
            $result.errorCode -cne 'UPDATE_INSTALLER_HASH_MISMATCH') {
            throw 'The incorrect-digest update did not fail before handoff.'
        }
        Assert-RegisteredInstallation $SourceVersion
        Assert-InstalledExecutable $ApplicationPath 'Wisp' $SourceVersion
        Assert-CanarySavedSettings
        Write-InstallerLifecycleMarker 'Published upgrade canary' 'digest rejected' $timer
        Write-Output 'Published updater rejected the incorrect digest and preserved the prior installation.'
        $helper.Dispose()
        $helper = $null
        $helperStarted = $false
        $request.expectedSha256 = $hash
        [IO.File]::WriteAllText($requestPath, ($request | ConvertTo-Json), [Text.UTF8Encoding]::new($false))
        $helper = New-InstallerProcess $stagedHelper @('--apply', "`"$requestPath`"")
        Write-InstallerLifecycleMarker 'Published upgrade canary' 'handoff started' $timer
        $helperStarted = $helper.Start()
        if (-not $helperStarted) { throw 'The published update helper could not start.' }
        Complete-CanaryParentHandoff $parent $ready
        Write-InstallerLifecycleMarker 'Published upgrade canary' 'parent exited' $timer
        if (-not $helper.WaitForExit(90000) -or $helper.ExitCode -ne 0) {
            throw 'The published updater did not finish installing and restarting the candidate.'
        }
        Assert-RegisteredInstallation
        Assert-InstalledExecutable $ApplicationPath 'Wisp'
        Assert-InstalledExecutable (Join-Path $installDirectory 'Wisp.Updater.exe') 'Wisp Update Helper'
        $deadline = [DateTime]::UtcNow.AddSeconds(30)
        $restarted = $false
        while ([DateTime]::UtcNow -lt $deadline -and -not $restarted) {
            foreach ($application in @(Get-Process -Name Wisp -ErrorAction SilentlyContinue)) {
                try {
                    $application.Refresh()
                    if ($application.Path -eq $ApplicationPath -and $application.MainWindowHandle -ne 0 -and
                        $application.MainWindowTitle.StartsWith('Wisp') -and $application.MainWindowTitle -ne 'Wisp Setup') {
                        Write-InstallerLifecycleMarker 'Published upgrade canary' 'window detected' $timer
                        Assert-CanaryWindowStable $application
                        $restarted = $true
                    }
                }
                finally { $application.Dispose() }
            }
            if (-not $restarted) { Start-Sleep -Milliseconds 200 }
        }
        if (-not $restarted) { throw 'The upgraded application did not reopen its main window.' }
        Write-InstallerLifecycleMarker 'Published upgrade canary' 'application restarted' $timer
        foreach ($file in $preservedFiles.Keys) {
            if ((Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash -cne $preservedFiles[$file]) {
                throw 'The published-version upgrade changed a saved user file.'
            }
        }
        Write-Output "Verified published updater $SourceVersion to $ExpectedVersion, restart and saved-file preservation."
        Write-InstallerLifecycleMarker 'Published upgrade canary' 'completed' $timer
    }
    finally {
        if ($null -ne $helper) {
            if ($helperStarted -and -not $helper.HasExited) { $helper.Kill($true); [void]$helper.WaitForExit(10000) }
            $helper.Dispose()
        }
        if ($parentStarted -and -not $parent.HasExited) { $parent.Kill($true); [void]$parent.WaitForExit(10000) }
        $parent.Dispose()
        $ready.Dispose()
        foreach ($application in @(Get-Process -Name Wisp -ErrorAction SilentlyContinue)) {
            try {
                if ($application.Path -eq $ApplicationPath -and -not $application.HasExited) {
                    $application.Kill($true)
                    if (-not $application.WaitForExit(10000)) { throw 'The upgraded canary application did not stop.' }
                }
            }
            finally { $application.Dispose() }
        }
    }
}

function Wait-ForRemoval {
    param(
        [string]$Path,
        [bool]$RegistryPath
    )

    $deadline = [DateTime]::UtcNow.AddSeconds(30)
    while (Test-Path -LiteralPath $Path) {
        if ([DateTime]::UtcNow -ge $deadline) {
            $kind = if ($RegistryPath) { 'registration' } else { 'file' }
            throw "The uninstaller did not remove its $kind before the deadline."
        }
        Start-Sleep -Milliseconds 200
    }
}

function Remove-CanaryPath {
    param(
        [string]$Path,
        [string]$Label
    )

    if (-not (Test-Path -LiteralPath $Path)) {
        return
    }

    try {
        Remove-Item -LiteralPath $Path -Recurse -Force
    }
    catch {
        Write-Warning "Could not remove the $Label during ephemeral-runner cleanup."
    }
}

if (Test-Path -LiteralPath $uninstallKey) {
    throw 'Refusing to run over an existing Wisp uninstall registration.'
}
if (Test-Path -LiteralPath $stateDirectory) {
    throw 'Refusing to run over an existing Wisp local-state directory.'
}

try {
    [System.IO.Directory]::CreateDirectory($canaryRoot) | Out-Null
    $ownsCanaryState = $true
    $installArguments = @(
        '/VERYSILENT',
        '/SUPPRESSMSGBOXES',
        '/NORESTART',
        '/SP-',
        "/DIR=`"$installDirectory`""
    )
    $freshLog = Join-Path $canaryRoot 'fresh-install.log'
    $updateLog = Join-Path $canaryRoot 'in-place-update.log'
    $reinstallLog = Join-Path $canaryRoot 'manual-reinstall.log'
    $uninstallLog = Join-Path $canaryRoot 'uninstall.log'

    Invoke-CheckedProcess $initialInstaller ($installArguments + @(
        "/LOG=`"$freshLog`"", '/LOGCLOSEAPPLICATIONS'
    )) 'Fresh installer canary' $freshLog
    Assert-RegisteredInstallation $initialVersion
    Assert-InstalledExecutable (Join-Path $installDirectory 'Wisp.exe') 'Wisp' $initialVersion
    Assert-InstalledExecutable (Join-Path $installDirectory 'Wisp.Updater.exe') 'Wisp Update Helper' $initialVersion
    if (-not (Test-Path -LiteralPath $setupMarker -PathType Leaf)) {
        throw 'A fresh installation did not require first-run setup.'
    }
    $canaryApplication = Join-Path $installDirectory 'Wisp.exe'
    Invoke-IsolatedCanaryApplication $canaryApplication {
        Assert-FirstRunSetupLaunch $canaryApplication
    }
    Wait-CanaryExecutableRelease $canaryApplication

    [System.IO.File]::WriteAllText(
        $settingsPath,
        $settingsSentinel,
        [System.Text.UTF8Encoding]::new($false))
    [System.IO.File]::Delete($setupMarker)

    if ($BaselineInstallerPath) {
        Invoke-IsolatedCanaryApplication $canaryApplication {
            Invoke-PublishedUpgrade $installer $canaryApplication $initialVersion
        }
        Wait-CanaryExecutableRelease $canaryApplication
        Assert-CanarySavedSettings
        $settingsSentinel = [IO.File]::ReadAllText($settingsPath)
    }
    else {
        Invoke-CheckedProcess $installer ($installArguments + @(
            '/WISPUPDATE', "/LOG=`"$updateLog`"", '/LOGCLOSEAPPLICATIONS'
        )) 'In-place update canary' $updateLog
    }
    Assert-RegisteredInstallation
    Assert-InstalledExecutable (Join-Path $installDirectory 'Wisp.exe') 'Wisp'
    Assert-InstalledExecutable (Join-Path $installDirectory 'Wisp.Updater.exe') 'Wisp Update Helper'
    if (Test-Path -LiteralPath $setupMarker) {
        throw 'An in-place update incorrectly required first-run setup again.'
    }
    if (-not (Test-Path -LiteralPath $settingsPath -PathType Leaf) -or
        [System.IO.File]::ReadAllText($settingsPath) -cne $settingsSentinel) {
        throw 'An in-place update did not preserve the existing settings file.'
    }

    # Running the installer by hand over the registered installation is the recovery the dashboard
    # recommends when automatic updates fail; it must preserve the completed setup as well.
    Invoke-CheckedProcess $installer ($installArguments + @(
        "/LOG=`"$reinstallLog`"", '/LOGCLOSEAPPLICATIONS'
    )) 'Manual reinstall canary' $reinstallLog
    Assert-RegisteredInstallation
    if (Test-Path -LiteralPath $setupMarker) {
        throw 'A manual reinstall over a registered installation incorrectly required first-run setup again.'
    }
    if (-not (Test-Path -LiteralPath $settingsPath -PathType Leaf) -or
        [System.IO.File]::ReadAllText($settingsPath) -cne $settingsSentinel) {
        throw 'A manual reinstall did not preserve the existing settings file.'
    }

    $uninstaller = Join-Path $installDirectory 'unins000.exe'
    Invoke-CheckedProcess $uninstaller @(
        '/VERYSILENT',
        '/SUPPRESSMSGBOXES',
        '/NORESTART',
        "/LOG=`"$uninstallLog`""
    ) 'Uninstaller canary' $uninstallLog
    Wait-ForRemoval (Join-Path $installDirectory 'Wisp.exe') $false
    Wait-ForRemoval $uninstaller $false
    Wait-ForRemoval $uninstallKey $true

    Write-Output 'Verified fresh install, Wisp Setup launch, in-place update and manual reinstall preservation, and uninstall.'
}
catch {
    Write-InstallerLifecycleFailure $_
    throw
}
finally {
    if ($ownsCanaryState) {
        Write-Output 'Installer lifecycle cleanup started.'
        Remove-CanaryPath $uninstallKey 'uninstall registration'
        Remove-CanaryPath $canaryRoot 'installation directory'
        Remove-CanaryPath $stateDirectory 'local-state directory'
        Write-Output 'Installer lifecycle cleanup completed.'
    }
}
