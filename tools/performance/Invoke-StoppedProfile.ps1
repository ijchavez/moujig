[CmdletBinding()]
param(
    [Parameter(Mandatory)][string] $Executable,
    [Parameter(Mandatory)][string] $OutputDirectory,
    [ValidateRange(1, 3)][int] $Repetitions = 3,
    [ValidateRange(0, 120)][int] $WarmupSeconds = 15,
    [ValidateRange(1, 180)][int] $MeasureSeconds = 45
)

$ErrorActionPreference = 'Stop'
[Globalization.CultureInfo]::CurrentCulture = [Globalization.CultureInfo]::InvariantCulture
if (-not [Environment]::UserInteractive -or [Diagnostics.Process]::GetCurrentProcess().SessionId -eq 0) {
    throw 'An interactive Windows session is required.'
}
if (Get-Process -Name MouJig -ErrorAction SilentlyContinue) {
    throw 'A MouJig process already exists. Preserve it and run the profile when its owner has closed it.'
}
Add-Type -Path (Join-Path $PSScriptRoot 'WindowMetrics.cs')
$exe = (Resolve-Path -LiteralPath $Executable).Path
if ([IO.Path]::GetFileName($exe) -cne 'MouJig.exe') { throw 'Select the production MouJig.exe.' }
$root = (New-Item -ItemType Directory -Path $OutputDirectory).FullName
$controller = [Diagnostics.Process]::GetCurrentProcess()
$collectorScript = Join-Path $PSScriptRoot 'Measure-Process.ps1'

function Start-Child([string] $Path, [string[]] $Arguments, [string] $LocalData) {
    $start = [Diagnostics.ProcessStartInfo]::new($Path)
    $start.UseShellExecute = $false
    $start.CreateNoWindow = $true
    foreach ($argument in $Arguments) { $start.ArgumentList.Add($argument) }
    $start.Environment['LOCALAPPDATA'] = $LocalData
    [Diagnostics.Process]::Start($start)
}

function Wait-Until([scriptblock] $Condition, [int] $Seconds) {
    $deadline = [Diagnostics.Stopwatch]::StartNew()
    while (-not (& $Condition)) {
        if ($deadline.Elapsed.TotalSeconds -ge $Seconds) { throw 'A window readiness condition timed out.' }
        Start-Sleep -Milliseconds 15
    }
}

$evidence = [Collections.Generic.List[object]]::new()
try {
    foreach ($repeat in 1..$Repetitions) {
        foreach ($visibility in @('Visible', 'Hidden')) {
            $scenario = if ($visibility -eq 'Visible') { "PERF-01-$repeat" } else { "PERF-02-$repeat" }
            $localData = (New-Item -ItemType Directory -Path (Join-Path $root "$scenario-local")).FullName
            $window = [IntPtr]::Zero
            $startedUtc = [DateTimeOffset]::UtcNow.ToString('o')
            $timer = [Diagnostics.Stopwatch]::StartNew()
            $proc = Start-Child $exe @() $localData
            $record = [ordered]@{
                Scenario = $scenario
                Pid = $proc.Id
                Executable = $exe
                Sha = (git rev-parse HEAD)
                StartedUtc = $startedUtc
                ControllerPid = $controller.Id
                ProcessStartReturnMs = $timer.Elapsed.TotalMilliseconds
                Dpi = $null
                VisibleMs = $null
                OperableMs = $null
                RestoredMs = $null
                IpcExitMs = $null
                SecondaryPid = $null
                SecondaryExitCode = $null
                ExitMs = $null
                ExitCode = $null
            }
            try {
                Wait-Until {
                    $proc.Refresh()
                    $proc.MainWindowHandle -ne [IntPtr]::Zero -and
                        [MouJig.Diagnostics.WindowMetrics]::IsWindowVisible($proc.MainWindowHandle)
                } 8
                $window = $proc.MainWindowHandle
                $record.VisibleMs = $timer.Elapsed.TotalMilliseconds
                $record.Dpi = [MouJig.Diagnostics.WindowMetrics]::GetDpiForWindow($window)
                Wait-Until { [MouJig.Diagnostics.WindowMetrics]::Ping($window, $proc.Id, 100) } 3
                $record.OperableMs = $timer.Elapsed.TotalMilliseconds
                if ($visibility -eq 'Hidden') {
                    [MouJig.Diagnostics.WindowMetrics]::Minimize($window, $proc.Id)
                    Wait-Until { -not [MouJig.Diagnostics.WindowMetrics]::IsWindowVisible($window) } 5
                }

                $csv = Join-Path $root "$scenario.csv"
                $arguments = @('-NoProfile', '-File', $collectorScript, '-ProcessId', $proc.Id, '-WindowHandle',
                    $window.ToInt64(), '-Scenario', $scenario, '-OutputPath', $csv, '-WarmupSeconds',
                    $WarmupSeconds, '-MeasureSeconds', $MeasureSeconds, '-Visibility', $visibility)
                $collector = Start-Child $controller.Path $arguments $localData
                try {
                    if (-not $collector.WaitForExit(($WarmupSeconds + $MeasureSeconds + 30) * 1000) -or
                        $collector.ExitCode -ne 0) {
                        throw "The collector failed for $scenario."
                    }
                }
                finally { $collector.Dispose() }

                if ($visibility -eq 'Hidden') {
                    $timer.Restart()
                    $secondary = Start-Child $exe @() $localData
                    try {
                        $record.SecondaryPid = $secondary.Id
                        Wait-Until { [MouJig.Diagnostics.WindowMetrics]::IsWindowVisible($window) } 5
                        $record.RestoredMs = $timer.Elapsed.TotalMilliseconds
                        if (-not $secondary.WaitForExit(5000)) { throw 'Secondary did not exit.' }
                        $record.IpcExitMs = $timer.Elapsed.TotalMilliseconds
                        $record.SecondaryExitCode = $secondary.ExitCode
                        if ($secondary.ExitCode -ne 0) { throw 'Restore IPC failed.' }
                    }
                    finally { $secondary.Dispose() }
                }
            }
            finally {
                if (-not $proc.HasExited) {
                    if ($window -eq [IntPtr]::Zero) { $window = $proc.MainWindowHandle }
                    if ($window -ne [IntPtr]::Zero) {
                        $timer.Restart()
                        [MouJig.Diagnostics.WindowMetrics]::Close($window, $proc.Id)
                        if ($proc.WaitForExit(5000)) {
                            $record.ExitMs = $timer.Elapsed.TotalMilliseconds
                        }
                    }
                }

                $record.ExitCode = if ($proc.HasExited) { $proc.ExitCode } else { $null }
                $evidence.Add([pscustomobject]$record)
                $evidence | Export-Csv -LiteralPath (Join-Path $root 'stopped-lifetime.csv') -NoTypeInformation -UseQuotes AsNeeded
                $proc.Dispose()
            }

            if ($record.ExitCode -ne 0) { throw "Normal Exit did not complete for $scenario." }
            Write-Output "$scenario completed. PID $($record.Pid)."
        }
    }
}
finally { $controller.Dispose() }
