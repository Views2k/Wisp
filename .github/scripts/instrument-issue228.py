from pathlib import Path
root=Path(".github/scripts")
worker=root/"Test-InstallerLifecycle.ps1"
sup=root/"Invoke-InstallerLifecycleCanary.ps1"
def insert(s,key,stage):
    assert s.count(key)==1,key
    whitespace=key[:len(key)-len(key.lstrip())]
    return s.replace(key,whitespace+"Write-FreezeTrace '"+stage+"'\n"+key)
def enable(s):
    k="$ErrorActionPreference = 'Stop'"
    assert s.count(k)==1
    return s.replace(k,k+"\n. (Join-Path $PSScriptRoot 'Issue228Trace.ps1')")
s=enable(worker.read_text())
items=[
('$installer = (Resolve-Path','input received'),
('    $profiles = @(Get-NetFirewallProfile','firewall profiles'),
('        New-NetFirewallRule -Name $ruleName','firewall create'),
('        & $Action','firewall verified'),
('        Get-NetFirewallRule -Name $ruleName -PolicyStore PersistentStore','firewall remove'),
('    if (-not $Ready.WaitOne(30000))','ready wait'),
('        if (-not $helper.WaitForExit(90000)','wait updater exit'),
('        Assert-InstalledExecutable $ApplicationPath \x27Wisp\x27\n','returned updater exit'),
('        $restarted = $false','find restarted app'),
('    [System.IO.Directory]::CreateDirectory($canaryRoot)','paths prepared'),
]
for key,stage in items:
    s=insert(s,key,stage)
k='    $message = "{0} {1}. utc={2:o} elapsed_ms={3}"'
assert s.count(k)==1
s=s.replace(k,'    Write-FreezeTrace ($Label + "|" + $Stage)\n'+k)
before='''    if ($Parent.HasExited -or -not $Parent.CloseMainWindow() -or
        -not $Parent.WaitForExit(10000) -or $Parent.ExitCode -ne 0) {'''
after='''    Write-FreezeTrace 'ready signalled'
    Write-FreezeTrace 'close window'
    $wasClosed = -not $Parent.HasExited -and $Parent.CloseMainWindow()
    Write-FreezeTrace 'wait parent exit'
    $finished = $wasClosed -and $Parent.WaitForExit(10000)
    Write-FreezeTrace 'returned parent exit'
    if (-not $finished -or $Parent.ExitCode -ne 0) {'''
assert s.count(before)==1
s=s.replace(before,after)
key="$stateDirectory = Join-Path $localApplicationData 'Wisp'"
assert s.count(key)==1
s=s.replace(key,"""if ($env:WISP_PATH_CONTROL -eq 'default') {
    $installDirectory = Join-Path $localApplicationData 'Programs/Wisp'
    if (Test-Path -LiteralPath $installDirectory) { throw 'Default application directory already exists.' }
} elseif ($env:WISP_PATH_CONTROL -ne 'temp') { throw 'Unknown path control.' }
"""+key)
key='    $freshLog = Join-Path'
assert s.count(key)==1
s=s.replace(key,"    if ($env:WISP_PATH_CONTROL -eq 'default') { $installArguments = @($installArguments | Where-Object { $_ -notlike '/DIR=*' }) }\n"+key)
key="""                    $application.Kill($true)
                    if (-not $application.WaitForExit(10000)) { throw 'The upgraded canary application did not stop.' }"""
assert s.count(key)==1
s=s.replace(key,"""                    if ($env:WISP_SHUTDOWN_CONTROL -eq 'graceful') {
                        Write-FreezeTrace 'restarted graceful close'
                        if (-not $application.CloseMainWindow() -or -not $application.WaitForExit(15000) -or $application.ExitCode -ne 0) {
                            throw 'The restarted application did not close normally.'
                        }
                        Write-FreezeTrace 'restarted graceful exit'
                    } elseif ($env:WISP_SHUTDOWN_CONTROL -eq 'forced') {
                        Write-FreezeTrace 'restarted forced close'
                        $application.Kill($true)
                        if (-not $application.WaitForExit(10000)) { throw 'The upgraded canary application did not stop.' }
                        Write-FreezeTrace 'restarted forced exit'
                    } else { throw 'Unknown Windows shutdown control.' }""")
worker.write_text(s,encoding="utf-8")
s=enable(sup.read_text())
for key,stage in [
("Add-Type -Path (Join-Path $PSScriptRoot 'InstallerLifecycleJob.cs')","load job code"),
(". (Join-Path $PSScriptRoot 'InstallerLifecycleStages.ps1')","job code loaded"),
("            $started = $Process.Start()","before worker start"),
("            $job.Assign($Process)","worker start returned"),
("        $Process.StandardInput.WriteLine('run')","worker assigned"),
("        $timer = [Diagnostics.Stopwatch]::StartNew()","worker handshake sent"),
("        if ($Process.ExitCode -ne 0)","worker wait ended"),
("            $job.Dispose()","job close requested"),
("            if ($started -and -not $assigned", "job close returned")]:
    s=insert(s,key,stage)
sup.write_text(s,encoding="utf-8")
