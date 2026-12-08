param([ValidateSet('curl','window','window-blocked')][string]$Case)
$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -cne 'true' -or $env:GITHUB_REF_NAME -cne 'investigate/installer-upgrade-228-dec07') {throw 'Disposable diagnostic job required.'}
. (Join-Path $PSScriptRoot 'Issue228Trace.ps1')
. (Join-Path $PSScriptRoot 'InstallerLifecycleStages.ps1')
$functions = @('Assert-FirstRunSetupLaunch','New-InstallerProcess','Write-InstallerLifecycleMarker','Invoke-IsolatedCanaryApplication')
$t=$null
$e=$null
$ast=[Management.Automation.Language.Parser]::ParseFile((Join-Path $PSScriptRoot 'Test-InstallerLifecycle.ps1'),[ref]$t,[ref]$e)
if ($e.Count) {throw 'Canary source did not parse.'}
foreach ($fn in $ast.FindAll({param($n) $n -is [Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -cin $functions},$false)) {
    . ([scriptblock]::Create($fn.Extent.Text))
}
if ($Case -ne 'curl') {
    $dir=Join-Path $env:RUNNER_TEMP ('wisp-window-control-'+[guid]::NewGuid().ToString('N'))
    [void][IO.Directory]::CreateDirectory($dir)
    $exe=Join-Path $dir 'Wisp.exe'
    $src=Join-Path $dir 'Window.cs'
    [IO.File]::WriteAllText($src,@'
using System;
using System.Windows;
public static class WindowControl
{
    [STAThread]
    public static void Main() { new Application().Run(new Window { Title = "Wisp Setup", Width = 300, Height = 200 }); }
}
'@)
    $framework=Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319'
    $compiler=Join-Path $framework 'csc.exe'
    $refs=@('PresentationCore','PresentationFramework','WindowsBase') | ForEach-Object { '/reference:'+(Join-Path $framework "WPF/$_.dll") }
    $refs += '/reference:'+(Join-Path $framework 'System.Xaml.dll')
    & $compiler /nologo /target:winexe /platform:x64 "/out:$exe" @refs $src
    if ($LASTEXITCODE -or !(Test-Path $exe)) {throw 'The inert x64 WPF control did not compile.'}
}
foreach ($n in 1..8) {
    Write-FreezeTrace "probe $n begin"
    switch ($Case) {
        'curl' { & (Join-Path $PSScriptRoot 'Test-InstallerNetworkIsolation.ps1') }
        'window' { Assert-FirstRunSetupLaunch $exe }
        'window-blocked' { Invoke-IsolatedCanaryApplication $exe { Assert-FirstRunSetupLaunch $exe } }
    }
    Write-FreezeTrace "probe $n end"
}
