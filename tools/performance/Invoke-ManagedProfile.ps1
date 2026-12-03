[CmdletBinding()]
param(
    [Parameter(Mandatory)][string] $Executable,
    [Parameter(Mandatory)][string] $OutputDirectory,
    [ValidateRange(1, 3)][int] $Repetitions = 3,
    [ValidateRange(0, 30)][int] $WarmupSeconds = 10,
    [ValidateRange(1, 60)][int] $MeasureSeconds = 30,
    [ValidateSet('3', '4', '5', '6')][int[]] $SteadyScenarios = @(3, 4, 5, 6),
    [ValidateSet('resources-sessions', 'resources-settings', 'resources-about-stopped', 'resources-about-running')]
    [string[]] $ResourceScenarios = @('resources-sessions', 'resources-settings', 'resources-about-stopped', 'resources-about-running'),
    [ValidateRange(1, 30)][int] $DialogCycles = 10,
    [switch] $SecondaryDisplay,
    [ValidateSet('All', 'Stable', 'Functional', 'Resources')][string] $Workload = 'All'
)

$ErrorActionPreference = 'Stop'
[Globalization.CultureInfo]::CurrentCulture = [Globalization.CultureInfo]::InvariantCulture
if (-not [Environment]::UserInteractive -or [Diagnostics.Process]::GetCurrentProcess().SessionId -eq 0) {
    throw 'An interactive Windows session is required.'
}
Add-Type -Path (Join-Path $PSScriptRoot 'WindowMetrics.cs')
$exe = (Resolve-Path -LiteralPath $Executable).Path
if ([IO.Path]::GetFileName($exe) -cne 'MouJig.UnitTests.exe') { throw 'Select the diagnostic apphost.' }
$root = (New-Item -ItemType Directory -Path $OutputDirectory).FullName
$controller = [Diagnostics.Process]::GetCurrentProcess()
$lifetime = [Collections.Generic.List[object]]::new()

function Start-Child([string] $Path, [string[]] $Arguments, [string] $LocalData) {
    $start = [Diagnostics.ProcessStartInfo]::new($Path)
    $start.UseShellExecute = $false
    $start.CreateNoWindow = $true
    foreach ($argument in $Arguments) { $start.ArgumentList.Add($argument) }
    $start.Environment['LOCALAPPDATA'] = $LocalData
    [Diagnostics.Process]::Start($start)
}

$scenarios = @(
    if ($Workload -in @('All', 'Stable')) {
        foreach ($iteration in 1..$Repetitions) {
            foreach ($id in $SteadyScenarios) { 'PERF-{0:D2}-{1}' -f $id, $iteration }
        }
    }
    if ($Workload -in @('All', 'Functional')) { 'functional' }
    if ($Workload -in @('All', 'Resources')) {
        $ResourceScenarios
    }
)
try {
    foreach ($scenario in $scenarios) {
        $run = (New-Item -ItemType Directory -Path (Join-Path $root $scenario)).FullName
        $local = (New-Item -ItemType Directory -Path (Join-Path $run 'local')).FullName
        $started = [DateTimeOffset]::UtcNow
        $timer = [Diagnostics.Stopwatch]::StartNew()
        $probe = Start-Child $exe @($run, $scenario, $DialogCycles, $SecondaryDisplay.IsPresent.ToString()) $local
        $exitCode = $null
        $closingToExit = $null
        $ready = $null
        try {
            $readyFile = Join-Path $run 'ready.json'
            while (-not (Test-Path -LiteralPath $readyFile)) {
                if ($probe.HasExited -or $timer.Elapsed.TotalSeconds -gt 25) {
                    throw "The probe did not become ready for $scenario."
                }
                Start-Sleep -Milliseconds 25
            }

            $ready = Get-Content -LiteralPath $readyFile -Raw | ConvertFrom-Json
            if ($ready.Pid -ne $probe.Id -or
                [MouJig.Diagnostics.WindowMetrics]::Owner([IntPtr]$ready.Window) -ne $probe.Id) {
                throw 'The diagnostic readiness record did not match the launched process.'
            }

            if ($scenario.StartsWith('PERF-', [StringComparison]::Ordinal)) {
                $requestedVisibility = if ($scenario -match '^PERF-0[46]-') { 'Hidden' } else { 'Visible' }
                if ($ready.State -ne 'Running' -or $ready.Visible -ne ($requestedVisibility -eq 'Visible')) {
                    throw "Unexpected steady state for $scenario."
                }
                $arguments = @('-NoProfile', '-File', (Join-Path $PSScriptRoot 'Measure-Process.ps1'), '-ProcessId',
                    $probe.Id, '-WindowHandle', $ready.Window, '-Scenario', $scenario, '-OutputPath',
                    (Join-Path $run 'samples.csv'), '-WarmupSeconds', $WarmupSeconds, '-MeasureSeconds',
                    $MeasureSeconds, '-Visibility', $requestedVisibility)
                $collector = Start-Child $controller.Path $arguments $local
                try {
                    if (-not $collector.WaitForExit(($WarmupSeconds + $MeasureSeconds + 30) * 1000) -or
                        $collector.ExitCode -ne 0) {
                        throw "The steady-state collector failed for $scenario."
                    }
                }
                finally { $collector.Dispose() }

                [MouJig.Diagnostics.WindowMetrics]::EndManagedProbe([IntPtr]$ready.Window, $probe.Id)
            }

            $arguments = @('-NoProfile', '-File', (Join-Path $PSScriptRoot 'Measure-Checkpoints.ps1'),
                '-ProcessId', $probe.Id, '-WindowHandle', $ready.Window, '-Directory', $run)
            $collector = Start-Child $controller.Path $arguments $local
            try {
                if (-not $probe.WaitForExit(150000)) { throw "The managed probe timed out in $scenario." }
                $exitCode = $probe.ExitCode
                if (-not $collector.WaitForExit(5000) -or $collector.ExitCode -ne 0 -or $exitCode -ne 0) {
                    throw "Probe or checkpoint collection failed in $scenario. Inspect the local output."
                }
                $closingFile = Join-Path $run 'closing.json'
                if (Test-Path -LiteralPath $closingFile) {
                    $closing = Get-Content -LiteralPath $closingFile -Raw | ConvertFrom-Json
                    $closingToExit = ($probe.ExitTime.ToUniversalTime() - ([DateTimeOffset]$closing.Utc).UtcDateTime).TotalMilliseconds
                }
            }
            finally { $collector.Dispose() }
        }
        finally {
            if (-not $probe.HasExited -and $ready) {
                [MouJig.Diagnostics.WindowMetrics]::EndManagedProbe([IntPtr]$ready.Window, $probe.Id)
                $null = $probe.WaitForExit(10000)
            }
            $lifetime.Add([pscustomobject]@{
                Scenario = $scenario
                Pid = $probe.Id
                Executable = $exe
                Sha = (git rev-parse HEAD)
                StartedUtc = $started.ToString('o')
                ControllerPid = $controller.Id
                ClosingToExitMs = $closingToExit
                ExitCode = $exitCode
            })
            $lifetime | Export-Csv -LiteralPath (Join-Path $root 'managed-lifetime.csv') -NoTypeInformation -UseQuotes AsNeeded
            $probe.Dispose()
        }
        Write-Output "$scenario completed."
    }
}
finally { $controller.Dispose() }
