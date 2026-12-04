param([Parameter(Mandatory)][string] $OutputDirectory)

$ErrorActionPreference = 'Stop'
$dir = (Resolve-Path -LiteralPath $OutputDirectory).Path
$shell = (Get-Process -Id $PID).Path
$fixturePath = Join-Path $dir 'DisposableWindow.ps1'
@'
param($Dir)
Add-Type -AssemblyName System.Windows.Forms
$form = [Windows.Forms.Form]::new()
$form.Text = 'MouJig watchdog cutoff fixture'
$label = [Windows.Forms.Label]::new()
$label.Text = 'Stopped'
$button = [Windows.Forms.Button]::new()
$button.Text = 'Start session'
$form.Controls.AddRange(@($label, $button))
$form.add_FormClosing({
    param($sender, $e)
    $e.Cancel = $true
    [Diagnostics.Stopwatch]::GetTimestamp() | Set-Content -LiteralPath (Join-Path $Dir 'close-received')
})
@{ window = $form.Handle.ToInt64(); status = $label.Handle.ToInt64(); button = $button.Handle.ToInt64() } |
    ConvertTo-Json -Compress | Set-Content -LiteralPath (Join-Path $Dir 'handles.tmp')
[IO.File]::Move((Join-Path $Dir 'handles.tmp'), (Join-Path $Dir 'handles.json'))
[Windows.Forms.Application]::Run($form)
'@ | Set-Content -LiteralPath $fixturePath

function Launch([string] $scriptPath, [string] $directory) {
    $info = [Diagnostics.ProcessStartInfo]::new($shell)
    $info.UseShellExecute = $false
    $info.CreateNoWindow = $true
    foreach ($arg in @('-NoProfile', '-File', $scriptPath, $directory)) { $info.ArgumentList.Add($arg) }
    [Diagnostics.Process]::Start($info)
}
$fixture = Launch $fixturePath $dir
$watcher = $null
try {
    $clock = [Diagnostics.Stopwatch]::StartNew()
    $handlesPath = Join-Path $dir 'handles.json'
    while (-not (Test-Path -LiteralPath $handlesPath) -and $clock.Elapsed.TotalSeconds -lt 5) { Start-Sleep -Milliseconds 40 }
    $handles = Get-Content -Raw -LiteralPath $handlesPath | ConvertFrom-Json
    $t0 = [Diagnostics.Stopwatch]::GetTimestamp()
    $frequency = [Diagnostics.Stopwatch]::Frequency
    @{
        pid = $fixture.Id; session = $fixture.SessionId; creationTicks = $fixture.StartTime.ToUniversalTime().Ticks
        window = $handles.window; button = $handles.button; status = $handles.status; options = @(); exe = $fixture.MainModule.FileName
        launchedTick = $t0; campaignDeadline = $t0 + 10 * $frequency; rev24 = $false
    } | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $dir 'identity.json')
    $watcher = Launch (Join-Path $PSScriptRoot 'Watch-Session.ps1') $dir
    if (-not $watcher.WaitForExit(12000) -or $watcher.ExitCode -ne 0 -or -not $fixture.HasExited) { throw 'Independent cutoff failed' }
    $close = Get-Content -Raw -LiteralPath (Join-Path $dir 'close-received')
    $forced = Get-Content -Raw -LiteralPath (Join-Path $dir 'forced.json') | ConvertFrom-Json
    $exit = Get-Content -Raw -LiteralPath (Join-Path $dir 'exited.json') | ConvertFrom-Json
    if (-not $forced.pathVerified -or $exit.tick -ge ($t0 + 10 * $frequency)) { throw 'Fixture did not meet the deadline or identity criteria' }
    [pscustomobject]@{
        fixtureOnly = $true; pid = $fixture.Id; session = $fixture.SessionId; creationTicks = $forced.creationTicks
        startTick = $t0; frequency = $frequency; closeReceivedTick = [long]$close; forceTick = $forced.tick
        exitTick = $exit.tick; exitCode = $exit.exitCode; deadlineSeconds = 10; pathVerified = $forced.pathVerified
    } | ConvertTo-Json
}
finally {
    if (-not $fixture.HasExited) { $fixture.Kill(); $fixture.WaitForExit() }
    $fixture.Dispose()
    if ($watcher) { $watcher.Dispose() }
}
