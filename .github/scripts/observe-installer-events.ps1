$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -cne 'true' -or $env:GITHUB_REF_NAME -cne 'investigate/installer-upgrade-228-dec07') { throw 'Disposable runner required.' }
$outputDirectory = Join-Path $env:GITHUB_WORKSPACE 'outputs/installer-lifecycle'
$query = [Diagnostics.Eventing.Reader.EventLogQuery]::new('Security', [Diagnostics.Eventing.Reader.PathType]::LogName, '*[System[(EventID=4688 or EventID=4689)]]')
$watcher = [Diagnostics.Eventing.Reader.EventLogWatcher]::new($query)
try {
    $null = Register-ObjectEvent $watcher EventRecordWritten -SourceIdentifier WispCanaryEvent
    $watcher.Enabled = $true
    [IO.File]::WriteAllText((Join-Path $outputDirectory 'events-ready'),'')
    $clock = [Diagnostics.Stopwatch]::StartNew()
    while ($clock.Elapsed.TotalMinutes -lt 9 -and !(Test-Path (Join-Path $outputDirectory 'recorder-finished'))) {
        $event = Wait-Event -SourceIdentifier WispCanaryEvent -Timeout 1
        if ($null -eq $event) { continue }
        $record = $event.SourceEventArgs.EventRecord
        try {
            if (!$record) { continue }
            $xml = [xml]$record.ToXml()
            $start = $record.Id -eq 4688
            $field = if ($start) { 'NewProcessName' } else { 'ProcessName' }
            $process = $xml.Event.EventData.Data | Where-Object { $_.Name -ceq $field } | Select-Object -First 1
            if (!$process) { continue }
            $file = [IO.Path]::GetFileName($process.InnerText)
            $label = switch -Regex ($file) {
                '^Wisp\.exe$' { 'app'; break }
                '^Wisp\.Updater\.exe$' { 'helper'; break }
                '^Wisp-Setup-[0-9.]+\.exe$' { 'setup'; break }
                '^Wisp-Setup-[0-9.]+\.tmp$' { 'setup-tmp'; break }
                '^unins[0-9]+\.(exe|tmp)$' { 'uninstaller'; break }
                '^Runner\.(Worker|Listener)\.exe$' { if (!$start) { 'runner' }; break }
            }
            if ($label) {
                $action = if ($start) { 'start' } else { 'end' }
                $stamp = $record.TimeCreated.ToUniversalTime().ToString('HH:mm:ss.fff')
                [IO.File]::AppendAllText((Join-Path $outputDirectory 'events.log'), "$stamp $label $action" + [Environment]::NewLine)
            }
        }
        finally {
            if ($record) { $record.Dispose() }
            Remove-Event -EventIdentifier $event.EventIdentifier
        }
    }
}
finally {
    $watcher.Enabled = $false
    Unregister-Event WispCanaryEvent -ErrorAction SilentlyContinue
    $watcher.Dispose()
}
