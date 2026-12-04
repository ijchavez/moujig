param([Parameter(Mandatory)][string] $TrialDirectory)

$ErrorActionPreference = 'Stop'
Add-Type -Path @((Join-Path $PSScriptRoot '../performance/WindowMetrics.cs'), (Join-Path $PSScriptRoot 'SessionProbe.cs'))
$expected = Get-Content -Raw -LiteralPath (Join-Path $TrialDirectory 'identity.json') | ConvertFrom-Json
$target = [Diagnostics.Process]::GetProcessById($expected.pid)
$null = $target.Handle
$frequency = [Diagnostics.Stopwatch]::Frequency
$window = [IntPtr]$expected.window
$button = [IntPtr]$expected.button
$status = [IntPtr]$expected.status
$options = @($expected.options | ForEach-Object { [IntPtr]$_ })
$armedFile = Join-Path $TrialDirectory 'armed'
$closeFile = Join-Path $TrialDirectory 'close-requested'
$writer = [IO.StreamWriter]::new((Join-Path $TrialDirectory 'session.jsonl'))
$writer.AutoFlush = $true
$cursor = $null
$registeredStart = $false
$startTick = 0L
$lastStoppedTick = 0L
$closeTick = 0L
$closeReachedStopped = $false
$visibilityMismatchReported = $false
$latest = $null

function Tick { [Diagnostics.Stopwatch]::GetTimestamp() }
function Record($kind, $data) {
    $entry = [ordered]@{ utc = [DateTimeOffset]::UtcNow.ToString('o'); tick = (Tick); kind = $kind; pid = $expected.pid; data = $data }
    $writer.WriteLine(($entry | ConvertTo-Json -Depth 5 -Compress))
}
function Signal($name, $data) {
    $file = Join-Path $TrialDirectory "$name.json"
    $data | ConvertTo-Json -Depth 5 -Compress | Set-Content -LiteralPath "$file.tmp"
    [IO.File]::Move("$file.tmp", $file)
}
function Confirm-Identity {
    return -not $target.HasExited -and $target.Id -eq $expected.pid -and $target.SessionId -eq $expected.session -and
        $target.StartTime.ToUniversalTime().Ticks -eq $expected.creationTicks -and
        [string]::Equals($target.MainModule.FileName, $expected.exe, [StringComparison]::OrdinalIgnoreCase)
}

try {
    if (-not (Confirm-Identity)) { throw 'Watchdog target identity mismatch' }
    foreach ($handle in @($window, $button, $status) + $options) {
        if ([MouJig.Diagnostics.WindowMetrics]::Owner($handle) -ne $target.Id) { throw 'Unexpected HWND owner' }
    }
    if ($expected.rev24) {
        $cursor = [IO.StreamWriter]::new((Join-Path $TrialDirectory 'cursor.csv'))
        $cursor.AutoFlush = $true
        $cursor.WriteLine('Utc,Tick,Read,X,Y,InputRead,LastInputTick,ForegroundHwnd,ForegroundPid,ButtonMask')
    }
    Record 'ready' @{ creationTicks = $expected.creationTicks; session = $expected.session; frequency = $frequency }
    Signal 'watch-ready' @{ tick = (Tick) }

    while (-not $target.HasExited) {
        $now = Tick
        $state = [MouJig.Diagnostics.SessionProbe]::ReadText($status)
        $action = [MouJig.Diagnostics.SessionProbe]::ReadText($button)
        $visible = [MouJig.Diagnostics.WindowMetrics]::IsWindowVisible($window)
        $enabled = [MouJig.Diagnostics.SessionProbe]::IsWindowEnabled($button)
        $editable = @($options | ForEach-Object { [MouJig.Diagnostics.SessionProbe]::IsWindowEnabled($_) })
        $isStopped = $state -eq 'Stopped' -and $action -eq 'Start session' -and $enabled -and $false -notin $editable
        $previous = $latest
        $latest = @{
            sampleStart = $now; state = $state; action = $action; visible = $visible; enabled = $enabled
            editable = $editable; stopped = $isStopped; lastInputTick = [MouJig.Diagnostics.SessionProbe]::LastInputTick()
        }
        Record 'sample' $latest
        if ($cursor) { $cursor.WriteLine([MouJig.Diagnostics.SessionProbe]::ReadCursor()) }

        if (Test-Path -LiteralPath $armedFile) {
            if (-not $registeredStart -and -not $isStopped -and $state -in @('Starting', 'Running', 'Stopping')) {
                if (-not $lastStoppedTick) { $lastStoppedTick = $expected.launchedTick }
                $startTick = $lastStoppedTick
                $registeredStart = $true
                Record 'operator-start-observed' @{ lowerBoundTick = $startTick; before = $previous; after = $latest; origin = $expected.startSource }
            }
            if ($state -eq 'Running' -and $action -eq 'Stop session' -and -not (Test-Path -LiteralPath (Join-Path $TrialDirectory 'running.json'))) {
                Signal 'running' @{ tick = (Tick); startTick = $startTick; visible = $visible }
            }
            if ($registeredStart -and -not $visibilityMismatchReported -and $visible -ne ($expected.visibility -eq 'Visible')) {
                $visibilityMismatchReported = $true
                Signal 'visibility-mismatch' @{ tick = (Tick); expected = $expected.visibility; observed = $latest }
            }
            if ($registeredStart -and $isStopped -and -not (Test-Path -LiteralPath (Join-Path $TrialDirectory 'stopped.json'))) {
                $stopped = Tick
                $origin = if ($closeTick) { 'After coordinated Close' } else { 'Operator Stop expected. See controller cue for control.' }
                Record 'stop-observed' @{ upperBoundTick = $stopped; before = $previous; after = $latest; origin = $origin }
                Signal 'stopped' @{ tick = $stopped; startTick = $startTick; activeSeconds = ($stopped - $startTick) / $frequency }
            }
        }
        if (-not $registeredStart -and $isStopped) { $lastStoppedTick = $now }

        # An emergency window close cannot dispatch the dynamic session action.
        $stoppedSignal = Test-Path -LiteralPath (Join-Path $TrialDirectory 'stopped.json')
        $unexpectedAdmission = $stoppedSignal -and $state -in @('Starting', 'Running')
        $age = if ($registeredStart) { ((Tick) - $startTick) / $frequency } else { 0 }
        $atCutoff = ($registeredStart -and -not $stoppedSignal -and $age -ge 79.5) -or
            ($unexpectedAdmission) -or ((Tick) -ge ($expected.campaignDeadline - 7 * $frequency))
        $normalCloseRequested = Test-Path -LiteralPath $closeFile
        if ($closeTick -eq 0 -and ($atCutoff -or $normalCloseRequested) -and -not $target.HasExited) {
            $closeTick = Tick
            $emergency = $atCutoff -or -not $isStopped
            $command = @{ tick = $closeTick; origin = 'independent watchdog'; before = $latest; emergency = $emergency; unexpectedAdmission = $unexpectedAdmission }
            Record 'window-close-dispatching' $command
            Signal 'close-dispatch' $command
            if (-not (Confirm-Identity)) { throw 'Close refused due to identity mismatch' }
            [MouJig.Diagnostics.WindowMetrics]::Close($window, $expected.pid)
            Record 'window-close-posted' @{ origin = 'independent watchdog'; dispatchTick = $closeTick }
        }
        # Once emergency cleanup confirms Stopped, allow normal process exit to settle.
        if ($closeTick -ne 0 -and $isStopped) { $closeReachedStopped = $true }
        $closeGrace = if ($closeReachedStopped -and -not $unexpectedAdmission) { 15 } else { 8 }
        $normalExitTimedOut = $closeTick -ne 0 -and (((Tick) - $closeTick) -ge ($closeGrace * $frequency) -or
            (Tick) -ge ($expected.campaignDeadline - $frequency / 2))
        $activeLimit = $registeredStart -and (-not $stoppedSignal -or $unexpectedAdmission) -and $age -ge 88.5
        if (($normalExitTimedOut -or $activeLimit) -and -not $target.HasExited) {
            if (-not (Confirm-Identity)) { throw 'Termination refused due to identity mismatch' }
            $command = @{ tick = (Tick); origin = 'independent watchdog'; before = $latest; creationTicks = $expected.creationTicks; session = $expected.session; pathVerified = $true }
            Record 'emergency-termination-dispatch' $command
            Signal 'forced' $command
            $target.Kill()
            if (-not $target.WaitForExit(1000)) { throw 'Isolated PID did not terminate within the verification window' }
        }
        Start-Sleep -Milliseconds 35
    }
    Record 'exited' @{ exitCode = $target.ExitCode; dispatchTick = $closeTick }
    Signal 'exited' @{ tick = (Tick); exitCode = $target.ExitCode }
}
finally {
    if ($cursor) { $cursor.Dispose() }
    $writer.Dispose()
    $target.Dispose()
}
