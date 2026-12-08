function Write-FreezeTrace([string]$Label) {
    $line = [DateTime]::UtcNow.ToString('HH:mm:ss.fff') + [char]9 + $Label + [Environment]::NewLine
    $file = Join-Path $env:GITHUB_WORKSPACE 'outputs/installer-lifecycle/trace.log'
    try { [IO.File]::AppendAllText($file, $line, [Text.UTF8Encoding]::new($false)) } catch [IO.IOException] { }
}
