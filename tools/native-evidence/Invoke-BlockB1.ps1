param(
    [Parameter(Mandatory)][string] $Executable,
    [Parameter(Mandatory)][string] $OutputDirectory,
    [switch] $StoppedSmoke
)

$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$exe = (Resolve-Path -LiteralPath $Executable).Path
$out = (Resolve-Path -LiteralPath $OutputDirectory).Path
$hz = [Diagnostics.Stopwatch]::Frequency
$session = (Get-Process -Id $PID).SessionId
$shell = (Get-Process -Id $PID).Path
$principal = [Security.Principal.WindowsPrincipal]::new([Security.Principal.WindowsIdentity]::GetCurrent())
if ($principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator) -or -not [Environment]::UserInteractive) {
    throw 'Use the interactive standard-user console.'
}
Add-Type -AssemblyName System.Windows.Forms, UIAutomationClient, UIAutomationTypes
Add-Type -Path @((Join-Path $repo 'tools/performance/WindowMetrics.cs'), (Join-Path $PSScriptRoot 'SessionProbe.cs'))
if ([MouJig.Diagnostics.SessionProbe]::WTSGetActiveConsoleSessionId() -ne $session) { throw 'The active console is unavailable' }
$baseline = Get-Content -Raw (Join-Path $repo 'docs/delivery/mj-h03-3/data/preflight.json') | ConvertFrom-Json -AsHashtable
$baseline = $baseline.Values | Where-Object { $_ -is [System.Collections.IDictionary] -and $_.Contains('ApphostSha256') }
if ((Get-FileHash -LiteralPath $exe).Hash -ne $baseline.ApphostSha256 -or
    (Get-FileHash -LiteralPath (Join-Path (Split-Path $exe) 'MouJig.dll')).Hash -ne $baseline.AssemblySha256) {
    throw 'The isolated Release does not match the Block A executable and assembly hashes'
}
if (Test-Path -LiteralPath (Join-Path $out 'campaign.json')) { throw 'Use a fresh evidence directory' }
if (-not $StoppedSmoke) {
    $powerReady = Get-Content -Raw (Join-Path $out 'power-ready.json') | ConvertFrom-Json
    if (-not $powerReady.parsed -or $powerReady.exitCode -ne 0 -or $powerReady.session -ne $session -or
        (Test-Path -LiteralPath (Join-Path $out 'power-finished'))) { throw 'The separate diagnostics reader is unavailable' }
}

$panel = [Windows.Forms.Form]::new()
$panel.Text = 'MouJig Block B.1 | Evidence and operator prompts'
$panel.TopMost = $true
$panel.Size = [Drawing.Size]::new(600, 210)
$panel.StartPosition = 'Manual'
$panel.Location = [Drawing.Point]::new(30, 40)
$label = [Windows.Forms.Label]::new()
$label.Font = [Drawing.Font]::new('Segoe UI', 11)
$label.Dock = 'Fill'
$label.Padding = [Windows.Forms.Padding]::new(12)
$panel.Controls.Add($label)
$next = [Windows.Forms.Button]::new()
$next.Text = 'Ready'
$next.Dock = 'Bottom'
$next.Height = 35
$panel.Controls.Add($next)
$script:accepted = $false
$script:canceled = $false
$next.add_Click({ $script:accepted = $true; $next.Visible = $false })
$panel.add_FormClosing({ param($sender, $e) $e.Cancel = $true; $script:canceled = $true })

function Tick { [Diagnostics.Stopwatch]::GetTimestamp() }
function Tell([string] $message) { $label.Text = $message; [Windows.Forms.Application]::DoEvents() }
function Wait-Until([scriptblock] $condition, [double] $seconds) {
    $deadline = (Tick) + $seconds * $hz
    do {
        [Windows.Forms.Application]::DoEvents()
        if (& $condition) { return $true }
        Start-Sleep -Milliseconds 35
    } while ((Tick) -lt $deadline)
    return $false
}
function Launch($file, [string[]] $arguments, $local) {
    $info = [Diagnostics.ProcessStartInfo]::new($file)
    $info.UseShellExecute = $false
    $info.CreateNoWindow = $true
    foreach ($argument in $arguments) { $info.ArgumentList.Add($argument) }
    if ($local) { $info.Environment['LOCALAPPDATA'] = $local }
    return [Diagnostics.Process]::Start($info)
}
function Write-Event($name, $data) {
    @{ utc = [DateTimeOffset]::UtcNow.ToString('o'); tick = (Tick); event = $name; data = $data } |
        ConvertTo-Json -Depth 5 -Compress | Add-Content -LiteralPath (Join-Path $dir 'commands.jsonl')
}
function Power-Rows {
    Get-Content -LiteralPath (Join-Path $out 'power.jsonl') | ConvertFrom-Json -ErrorAction SilentlyContinue |
        Where-Object { $_.parsed -and $_.exitCode -eq 0 -and $_.session -eq $session }
}
function Wait-Operator([string] $message, [double] $seconds) {
    $script:accepted = $false
    $next.Visible = $true
    Tell $message
    if (-not (Wait-Until { $script:accepted -or $script:canceled } $seconds) -or $script:canceled) { throw 'Operator did not confirm readiness' }
}

$trials = if ($StoppedSmoke) { @('Stopped-smoke') } else { @('PERF-06-B1-1', 'PERF-06-B1-2', 'PERF-03-B1-1', 'PERF-03-B1-2', 'PERF-04-B1-1', 'PERF-04-B1-2') }
$totalActive = 0.0
$results = [Collections.Generic.List[object]]::new()
$campaignError = $null
$start = 0L
try {
    $panel.Show()
    if (-not $StoppedSmoke) { Wait-Operator 'Pulsa Ready para comenzar. Solo vos vas a pulsar Start y Stop. Cuando indiquemos Stop, verificá que el menú diga Stop session y pulsalo una sola vez.' 120 }
    $start = Tick
    $campaignDeadline = $start + 900 * $hz
    foreach ($name in $trials) {
        if ($name -eq 'PERF-03-B1-1' -and @($results | Where-Object { $_.name -like 'PERF-06-*' -and $_.result -eq 'PASS' }).Count -ne 2) {
            throw 'Two valid PERF-06 results are required before any Mouse Jiggler activation'
        }
        if ($script:canceled -or ((Tick) + 124 * $hz) -gt $campaignDeadline -or $totalActive + 90 -gt 540) { throw 'Campaign budget or operator cancellation' }
        if (Get-Process MouJig -ErrorAction SilentlyContinue) { throw 'A conflicting MouJig process exists' }
        $keepAwake = $name -notmatch '^PERF-0[34]'
        $hidden = $name -match '^PERF-0[46]'
        $rev24 = $name -eq 'PERF-04-B1-1'
        $source = if ($hidden) { 'operator / Explorer notification-area menu' } else { 'operator / main window' }
        $dir = (New-Item -ItemType Directory -Path (Join-Path $out $name)).FullName
        $prefs = New-Item -ItemType Directory -Path (Join-Path $dir 'local/MouJig')
        $profile = Get-Content -Raw (Join-Path $repo 'docs/delivery/mj-h02-3/native-default-settings.json') | ConvertFrom-Json
        $profile.preferences.session.mode = if ($keepAwake) { 'keepAwake' } else { 'mouseJiggler' }
        $profile | ConvertTo-Json -Depth 7 | Set-Content -LiteralPath (Join-Path $prefs 'settings.json')
        $launchTick = Tick
        $target = Launch $exe @() $prefs.Parent.FullName
        $summary = [ordered]@{ name = $name; pid = $target.Id; result = 'INCONCLUSIVE'; activeSeconds = $null }
        $watch = $collector = $null
        $window = 0
        $fail = $false
        $script:post = @()
        try {
            Tell "$name | Preparando Release aislado. Esperá la indicación de Start."
            if (-not (Wait-Until { $target.Refresh(); $target.MainWindowHandle -ne 0 } 8)) { throw 'No main HWND' }
            $window = $target.MainWindowHandle
            $mode = if ($keepAwake) { 'Keep Awake' } else { 'Mouse Jiggler' }
            $button = [MouJig.Diagnostics.SessionProbe]::FindChild($window, 'Start session')
            $status = [MouJig.Diagnostics.SessionProbe]::FindChild($window, 'Stopped')
            $settings = [MouJig.Diagnostics.SessionProbe]::FindChild($window, 'Settings')
            $modeHandle = [MouJig.Diagnostics.SessionProbe]::FindChild($window, $mode)
            $formElement = [Windows.Automation.AutomationElement]::FromHandle($window)
            $observedOptions = @( $modeHandle.ToInt64(), $settings.ToInt64() )
            $optionNames = if ($keepAwake) { @('Maximum duration', 'Keep display on') } else { @('Maximum duration', 'Interval', 'Nominal movement') }
            foreach ($optionName in $optionNames) {
                $condition = [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::NameProperty, $optionName)
                $option = $formElement.FindFirst([Windows.Automation.TreeScope]::Descendants, $condition)
                if (-not $option -or -not $option.Current.NativeWindowHandle) { throw "No verified HWND for $optionName" }
                $observedOptions += [long]$option.Current.NativeWindowHandle
            }
            if ($button -eq 0 -or $status -eq 0 -or 0 -in $observedOptions -or $target.SessionId -ne $session) { throw 'Could not verify Stopped controls or target session' }
            $identity = [ordered]@{
                name = $name; pid = $target.Id; creationTicks = $target.StartTime.ToUniversalTime().Ticks; session = $session
                window = $window.ToInt64(); button = $button.ToInt64(); status = $status.ToInt64(); options = $observedOptions
                exe = $exe; launchedTick = $launchTick; campaignDeadline = $campaignDeadline; rev24 = $rev24
                visibility = $(if ($hidden) { 'Hidden' } else { 'Visible' }); startSource = $source; stopSource = $source
                fixtureHwnd = $panel.Handle.ToInt64(); dpi = [MouJig.Diagnostics.WindowMetrics]::GetDpiForWindow($window)
                releaseSha = '178ae4428d2c3b97acd8d1e16073bcda7491a80e'; mode = $mode
                preferencesSha256 = (Get-FileHash -LiteralPath (Join-Path $prefs 'settings.json')).Hash
            }
            $identity | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $dir 'identity.json')
            if ($hidden -or $StoppedSmoke) {
                Write-Event 'minimize-dispatch' @{ origin = 'controller'; before = 'Visible'; pid = $target.Id }
                [MouJig.Diagnostics.WindowMetrics]::Minimize($window, $target.Id)
                if (-not (Wait-Until { -not [MouJig.Diagnostics.WindowMetrics]::IsWindowVisible($window) } 3)) { throw 'Main window did not enter the tray' }
                $hiddenElement = [Windows.Automation.AutomationElement]::FromHandle($window)
                $null = $hiddenElement.Current.Name
                if ([MouJig.Diagnostics.WindowMetrics]::IsWindowVisible($window)) { throw 'Read-only UI Automation query changed visibility' }
                Write-Event 'minimize-observed' @{ after = 'Hidden'; uiaQueryKeptWindowHidden = $true }
                $identity.visibility = 'Hidden'
                $identity | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $dir 'identity.json')
            }
            $watch = Launch $shell @('-NoProfile', '-File', (Join-Path $PSScriptRoot 'Watch-Session.ps1'), $dir) $null
            if (-not $StoppedSmoke) { $collector = Launch $shell @('-NoProfile', '-File', (Join-Path $PSScriptRoot 'Collect-Session.ps1'), $dir) $null }
            $stoppedPath = Join-Path $dir 'stopped.json'
            $runningPath = Join-Path $dir 'running.json'
            $closePath = Join-Path $dir 'close-requested'
            if (-not (Wait-Until { (Test-Path (Join-Path $dir 'watch-ready.json')) -and ($StoppedSmoke -or (Test-Path (Join-Path $dir 'collector-ready'))) } 7)) { throw 'Watchdog or collector did not arm' }
            if ($StoppedSmoke) { $summary.result = 'SMOKE'; continue }

            $script:before = $null
            if (-not (Wait-Until { $script:before = @(Power-Rows | Where-Object { $_.startTick -ge $launchTick }) | Select-Object -Last 1; $null -ne $script:before } 4) -or $script:before.requests.Count -ne 0) {
                throw 'Missing or contaminated power baseline before Start'
            }
            if ([MouJig.Diagnostics.WindowMetrics]::IsWindowVisible($window) -eq $hidden -or $watch.HasExited) { throw 'Visibility or watchdog failed before Start' }
            New-Item -ItemType File -Path (Join-Path $dir 'armed') | Out-Null
            Write-Event 'start-cue' @{ origin = $source; before = 'Stopped'; powerBefore = $script:before }
            $launchInstruction = if ($hidden) { 'Desde el menú real de la bandeja de Explorer, pulsá Start session una sola vez.' } else { 'En la ventana de MouJig, pulsá Start session una sola vez.' }
            Tell "$name | START. $launchInstruction"
            if (-not (Wait-Until { (Test-Path $runningPath) -or $watch.HasExited -or $script:canceled } 20) -or -not (Test-Path $runningPath)) { throw 'Running was not confirmed before the Start timeout' }
            $running = Get-Content -Raw $runningPath | ConvertFrom-Json
            $summary.startTick = $running.startTick
            if ($running.visible -eq $hidden) { throw 'Unexpected window visibility after Start' }
            $safeSpot = if ($rev24) { 'Hacé clic en el texto de este panel y dejá quieto el puntero hasta el aviso de Stop.' } else { 'Mantené el escritorio y la ventana en su estado actual.' }
            Tell "$name | Running. $safeSpot Esperá a STOP."
            $cue = $preparationCue = $false
            while (-not (Test-Path $stoppedPath) -and -not $target.HasExited -and -not $watch.HasExited) {
                $age = ((Tick) - $running.startTick) / $hz
                if (-not $cue -and ((Test-Path (Join-Path $dir 'collector-done')) -or (Test-Path (Join-Path $dir 'collector-error')) -or $age -ge 76 -or $script:canceled)) {
                    $cue = $true
                    $summary.stopCueTick = Tick
                    Write-Event 'stop-cue' @{ origin = $source; before = 'Running'; ageSeconds = $age }
                    $stopInstruction = if ($hidden) { 'En el menú real de la bandeja, verificá que diga Stop session y pulsalo una sola vez.' } else { 'En la ventana de MouJig, verificá que diga Stop session y pulsalo una sola vez.' }
                    Tell "$name | STOP AHORA. $stopInstruction Si aparece Stop and Exit, confirmá la salida de la copia de prueba."
                    [System.Media.SystemSounds]::Exclamation.Play()
                } elseif (-not $cue -and -not $preparationCue -and $age -ge 69) {
                    $preparationCue = $true
                    if ($hidden) { Tell "$name | Abrí el menú de bandeja y prepará Stop session. Esperá a STOP AHORA sin pulsarlo." }
                }
                [Windows.Forms.Application]::DoEvents()
                Start-Sleep -Milliseconds 35
            }
            if (-not (Test-Path $stoppedPath) -or (Test-Path (Join-Path $dir 'close-dispatch.json'))) { throw 'Normal Stop was not confirmed before emergency close' }
            $stopped = Get-Content -Raw $stoppedPath | ConvertFrom-Json
            $summary.activeSeconds = $stopped.activeSeconds
            $totalActive += $stopped.activeSeconds
            $observe = if ($rev24) { 34 } elseif ($keepAwake) { 32 } else { 1 }
            Tell "$name | Stopped. Observando durante $observe s. No pulses ningún comando de MouJig."
            $null = Wait-Until {
                if ($keepAwake) {
                    $script:post = @(Power-Rows | Where-Object { $_.startTick -ge $stopped.tick })
                    if ($script:post.requests.Count -gt 0 -and ((Tick) - $script:post[-1].endTick) / $hz -ge 0.15) { return $true }
                }
                $target.HasExited -or $watch.HasExited -or ((Tick) - $stopped.tick) / $hz -ge $observe
            } ($observe + 3)
            $observedEnd = Tick
            $summary.observedAfterStopSeconds = ($observedEnd - $stopped.tick) / $hz
            $samples = @(Get-Content -LiteralPath (Join-Path $dir 'session.jsonl') | ConvertFrom-Json -ErrorAction SilentlyContinue | Where-Object kind -eq 'sample')
            $postSamples = @($samples | Where-Object { $_.data.sampleStart -ge $stopped.tick -and $_.tick -le $observedEnd })
            $unexpected = @($postSamples | Where-Object { -not $_.data.stopped -or $_.data.visible -eq $hidden })
            $activeSamples = @($samples | Where-Object { $_.tick -ge $running.tick -and $_.tick -le $stopped.tick })
            if ($keepAwake) {
                $during = @(Power-Rows | Where-Object { $_.startTick -ge $running.tick -and $_.endTick -le $stopped.tick })
                $post = @($script:post | Where-Object { $_.endTick -le $observedEnd })
                $summary.powerDuring = $during
                $summary.powerAfter = $post
                $summary.postCheckpoints = @(foreach ($second in 2,5,10,30) {
                    @($post | Where-Object { [Math]::Abs(($_.startTick - $stopped.tick) / $hz - $second) -le 1 }) | Select-Object -First 1
                })
                if ($post.requests.Count -gt 0) {
                    $request = $post | Where-Object { $_.requests.Count -gt 0 } | Select-Object -First 1
                    $preceding = $samples | Where-Object { $_.tick -le $request.startTick } | Select-Object -Last 1
                    $following = $postSamples | Where-Object { $_.data.sampleStart -ge $request.endTick } | Select-Object -First 1
                    $fail = $unexpected.Count -eq 0 -and $preceding.data.stopped -and $following.data.stopped -and
                        ($following.tick - $preceding.tick) / $hz -le 0.3
                    throw 'An own SYSTEM or DISPLAY request was observed after Stop'
                }
                if ($summary.postCheckpoints.Count -ne 4 -or $summary.observedAfterStopSeconds -lt 30 -or
                    -not ($during.requests | Where-Object { $_.category -eq 'SYSTEM' -and $_.expectedReason }) -or
                    ($during.requests | Where-Object category -eq 'DISPLAY')) { throw 'Required Keep Awake request observations are incomplete or inconsistent' }
            }
            $gaps = for ($i = 1; $i -lt $postSamples.Count; $i++) { ($postSamples[$i].tick - $postSamples[$i - 1].tick) / $hz }
            if ($target.HasExited -or $watch.HasExited -or $postSamples.Count -lt 2 -or $unexpected.Count -or ($gaps | Where-Object { $_ -gt 0.3 }) -or
                ($activeSamples | Where-Object { $_.data.visible -eq $hidden }) -or -not $cue -or
                -not (Test-Path (Join-Path $dir 'collector-done')) -or $stopped.activeSeconds -gt 90) {
                throw 'The observed state, visibility, timing or samples did not meet the protocol'
            }
            $summary.result = 'PASS'
            if ($rev24) { $summary.rev24 = 'Pending review of tray origin, cursor deltas, and operator activity' }
        }
        catch {
            $summary.error = $_.Exception.Message
            if ($fail) { $summary.result = 'FAIL' }
            if (-not $summary.startTick -or $fail -or $script:canceled) { throw }
        }
        finally {
            if (-not $target.HasExited) {
                Write-Event 'window-close-requested' @{ origin = 'controller'; pid = $target.Id }
                if ($watch -and -not $watch.HasExited) {
                    New-Item -ItemType File -Path (Join-Path $dir 'close-requested') -Force | Out-Null
                } elseif ($window -ne 0) {
                    [MouJig.Diagnostics.WindowMetrics]::Close($window, $target.Id)
                }
                if (-not (Wait-Until { $target.HasExited } 10)) { $summary.result = 'FAIL'; $summary.cleanup = 'PID still alive' }
            }
            if ($watch -and $target.HasExited) { $null = Wait-Until { $watch.HasExited } 2 }
            if (Test-Path (Join-Path $dir 'forced.json')) { $summary.result = 'FAIL'; $summary.cleanup = 'Forced termination' }
            $summary.exitCode = if ($target.HasExited) { $target.ExitCode }
            if ($target.HasExited -and $target.ExitCode -ne 0) { $summary.result = 'FAIL' }
            $summary | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $dir 'result.json')
            $results.Add([pscustomobject]$summary)
            $target.Dispose()
            if ($watch) { $watch.Dispose() }
            if ($collector) { $collector.Dispose() }
            if ($summary.result -eq 'FAIL') { throw "$name failed. $($summary.error) $($summary.cleanup)" }
        }
    }
}
catch { $campaignError = $_.ScriptStackTrace + "`n" + $_.Exception.Message }
finally {
    $end = Tick
    if (-not $StoppedSmoke) { New-Item -ItemType File -Path (Join-Path $out 'power-stop') -Force | Out-Null }
    [ordered]@{ startedTick = $start; endTick = $end; frequency = $hz; activeSeconds = $totalActive; error = $campaignError; trials = $results.ToArray() } |
        ConvertTo-Json -Depth 9 | Set-Content -LiteralPath (Join-Path $out 'campaign.json')
    Tell "Finalizado. Corridas registradas: $($results.Count). $campaignError"
    $null = Wait-Until { $false } 4
    $panel.Dispose()
}
if ($campaignError) { throw $campaignError }
