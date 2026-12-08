$ErrorActionPreference='Stop'
if ($env:GITHUB_ACTIONS -cne 'true' -or $env:GITHUB_REF_NAME -cne 'investigate/installer-upgrade-228-dec07' -or $env:TRACE_RUNNER -notmatch '^(?:graceful|forced)-[12]$') { throw 'Isolated Windows 11 workflow required.' }
$token=$env:TRACE_TOKEN
Remove-Item Env:TRACE_TOKEN
$dest=Join-Path $env:GITHUB_WORKSPACE 'outputs/installer-lifecycle'
$uri="https://api.github.com/repos/Views2k/Wisp/statuses/$env:GITHUB_SHA"
$context="installer-os-events/$env:GITHUB_RUN_ID/$env:TRACE_RUNNER"
$headers=@{Authorization="Bearer $token";Accept='application/vnd.github+json';'User-Agent'='Wisp-Installer-Diagnostics'}
function Send-SystemStage([string]$label,[string]$state='pending') {
    $body=@{context=$context;description=$label;state=$state;target_url="https://github.com/Views2k/Wisp/actions/runs/$env:GITHUB_RUN_ID"} | ConvertTo-Json -Compress
    try { $null=Invoke-RestMethod -Method Post -Uri $uri -Headers $headers -Body $body -ContentType 'application/json' -TimeoutSec 4 } catch { return $false }
    return $true
}
$providers=@{
    'WispInstallerControl'='control'; 'Microsoft-Windows-Kernel-Power'='power'
    'Microsoft-Windows-Kernel-General'='kernel'; 'EventLog'='eventlog'; 'USER32'='session'
    'Microsoft-Windows-WER-SystemErrorReporting'='bugcheck'; 'Microsoft-Windows-WHEA-Logger'='hardware'
    'disk'='disk'; 'stornvme'='storage'; 'storahci'='storage'; 'storport'='storage'
    'Ntfs'='filesystem'; 'Microsoft-Windows-Ntfs'='filesystem'; 'volmgr'='volume'
    'Display'='display'; 'Microsoft-Windows-Resource-Exhaustion-Detector'='memory'
    'Microsoft-Windows-NDIS'='adapter'; 'Microsoft-Windows-TCPIP'='network'; 'Tcpip'='network'
    'Microsoft-Windows-NetworkProfile'='network-profile'; 'Application Error'='application-error'
    'Application Hang'='application-hang'; 'Windows Error Reporting'='error-report'
    '.NET Runtime'='runtime'; 'Microsoft-Windows-Windows Defender'='antivirus'
}
$watchers=@()
$clock=[Diagnostics.Stopwatch]::StartNew()
$control=$false
$observed=0
try {
    $available=@([Diagnostics.Eventing.Reader.EventLogSession]::GlobalSession.GetLogNames())
    foreach($channel in @('System','Application','Microsoft-Windows-NetworkProfile/Operational','Microsoft-Windows-Windows Defender/Operational')) {
        if ($channel -notin $available -and $channel -notin @('System','Application')) { continue }
        $query = switch ($channel) {
            'System' { '*[System[(Level=1 or Level=2 or Level=3 or EventID=42 or EventID=107 or EventID=109 or EventID=1074 or EventID=6005 or EventID=6006)]]' }
            'Application' { "*[System[(Level=1 or Level=2 or Level=3 or EventID=1000 or EventID=1001 or EventID=1002 or Provider[@Name='WispInstallerControl'])]]" }
            'Microsoft-Windows-NetworkProfile/Operational' { '*[System[(EventID=10000 or EventID=10001)]]' }
            default { '*[System[(EventID=1116 or EventID=1117 or EventID=5001)]]' }
        }
        $q=[Diagnostics.Eventing.Reader.EventLogQuery]::new($channel,[Diagnostics.Eventing.Reader.PathType]::LogName,$query)
        $w=[Diagnostics.Eventing.Reader.EventLogWatcher]::new($q)
        $null=Register-ObjectEvent $w EventRecordWritten -SourceIdentifier ("WispSystem"+$watchers.Count)
        $w.Enabled=$true
        $watchers+= $w
    }
    [IO.File]::WriteAllText((Join-Path $dest 'system-subscribed'),'')
    while ($clock.Elapsed.TotalMinutes -lt 9) {
        $e = Wait-Event -Timeout 1
        if ($e) {
            $record=$e.SourceEventArgs.EventRecord
            try {
                if ($record -and $providers.ContainsKey($record.ProviderName)) {
                    $kind=$providers[$record.ProviderName]
                    $stamp=$record.TimeCreated.ToUniversalTime().ToString('HH:mm:ss.fff')
                    $label="$stamp $kind $($record.Id)"
                    if ($kind -eq 'control' -and $record.Id -eq 200) {
                        if (Send-SystemStage "$label; $($watchers.Count) event channels") { $control=$true; [IO.File]::WriteAllText((Join-Path $dest 'system-control-seen'),'') }
                    } else {
                        [void](Send-SystemStage $label)
                        $observed++
                    }
                    [IO.File]::AppendAllText((Join-Path $dest 'system-events.log'),$label+[Environment]::NewLine)
                }
            } finally { if ($record) { $record.Dispose() }; Remove-Event -EventIdentifier $e.EventIdentifier }
        }
        if ($control -and (Test-Path (Join-Path $dest 'recorder-finished'))) {
            [void](Send-SystemStage "complete, $observed selected Windows events" 'success'); break
        }
    }
} finally {
    for ($n=0; $n -lt $watchers.Count; $n++) {
        $watchers[$n].Enabled=$false; Unregister-Event ("WispSystem"+$n) -ErrorAction SilentlyContinue; $watchers[$n].Dispose()
    }
}
