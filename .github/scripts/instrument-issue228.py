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
key="""    Invoke-IsolatedCanaryApplication $canaryApplication {
        Assert-FirstRunSetupLaunch $canaryApplication
    }"""
assert s.count(key)==1
s=s.replace(key,"""    if ($env:WISP_COMPONENT_CONTROL -eq 'app-only') {
        foreach ($n in 1..6) {
            Write-FreezeTrace "probe $n begin"
            Invoke-IsolatedCanaryApplication $canaryApplication { Assert-FirstRunSetupLaunch $canaryApplication }
            Write-FreezeTrace "probe $n end"
        }
    } elseif ($env:WISP_COMPONENT_CONTROL -ne 'install-only') {
        throw 'Unknown diagnostic component.'
    }
""")
key="""    if ($BaselineInstallerPath) {
        Invoke-IsolatedCanaryApplication $canaryApplication {"""
assert s.count(key)==1
s=s.replace(key,"""    if ($env:WISP_COMPONENT_CONTROL -eq 'install-only') {
        foreach ($n in 1..6) {
            Write-FreezeTrace "probe $n begin"
            Invoke-CheckedProcess $installer ($installArguments + @('/WISPUPDATE', "/LOG=`"$updateLog`"", '/LOGCLOSEAPPLICATIONS')) 'In-place update canary' $updateLog
            Assert-RegisteredInstallation
            Assert-InstalledExecutable $canaryApplication 'Wisp'
            Write-FreezeTrace "probe $n end"
        }
    } elseif ($BaselineInstallerPath) {
        Invoke-IsolatedCanaryApplication $canaryApplication {""")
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
