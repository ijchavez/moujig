[CmdletBinding()]
param(
    [Parameter(Mandatory)][int] $ProcessId,
    [Parameter(Mandatory)][long] $WindowHandle,
    [Parameter(Mandatory)][string] $Scenario,
    [Parameter(Mandatory)][string] $OutputPath,
    [ValidateRange(0, 120)][int] $WarmupSeconds = 15,
    [ValidateRange(1, 180)][int] $MeasureSeconds = 45,
    [Parameter(Mandatory)][ValidateSet('Visible', 'Hidden')][string] $Visibility
)

$ErrorActionPreference = 'Stop'
[Globalization.CultureInfo]::CurrentCulture = [Globalization.CultureInfo]::InvariantCulture
Add-Type -Path (Join-Path $PSScriptRoot 'WindowMetrics.cs')
$target = [Diagnostics.Process]::GetProcessById($ProcessId)
$collector = [Diagnostics.Process]::GetCurrentProcess()
$targetClock = [Diagnostics.Stopwatch]::StartNew()
$expectedVisible = $Visibility -eq 'Visible'
$sampleSequence = @(
    @{ Phase = 'Initial'; Due = 0 }
    @{ Phase = 'Measure'; Due = $WarmupSeconds }
    for ($second = 1; $second -le $MeasureSeconds; $second++) {
        @{ Phase = 'Measure'; Due = $WarmupSeconds + $second }
    }
)

try {
    $processHandle = $target.Handle
    $invalid = 0
    & { foreach ($sample in $sampleSequence) {
        $remaining = $sample.Due - $targetClock.Elapsed.TotalSeconds
        if ($remaining -gt 0) {
            Start-Sleep -Milliseconds ([int][Math]::Ceiling($remaining * 1000))
        }

        $target.Refresh()
        $timestamp = $targetClock.Elapsed.TotalSeconds
        $cpu = $target.TotalProcessorTime.TotalSeconds
        $workingSet = $target.WorkingSet64
        $privateBytes = $target.PrivateMemorySize64
        $handles = $target.HandleCount
        $threads = $target.Threads.Count
        $gdi = [MouJig.Diagnostics.WindowMetrics]::GetGuiObjects($processHandle, 0)
        $user = [MouJig.Diagnostics.WindowMetrics]::GetGuiObjects($processHandle, 1)
        $window = [IntPtr]$WindowHandle
        $owner = [MouJig.Diagnostics.WindowMetrics]::Owner($window)
        $visible = [MouJig.Diagnostics.WindowMetrics]::IsWindowVisible($window)
        $state = if ($owner -ne $ProcessId) { 'WindowUnavailable' }
            elseif ($visible -ne $expectedVisible) { 'VisibilityMismatch' }
            elseif ($gdi -le 0 -or $user -le 0) { 'GuiResourceCountUnavailable' }
            else { 'Valid' }
        $system = [MouJig.Diagnostics.WindowMetrics]::GetMachineTimes()
        if ($state -ne 'Valid') { $invalid++ }
        [pscustomobject]@{
            Scenario = $Scenario
            Phase = $sample.Phase
            DueSeconds = $sample.Due
            MonotonicSeconds = $timestamp
            Pid = $ProcessId
            Utc = [DateTimeOffset]::UtcNow.ToString('o')
            CpuSeconds = $cpu
            WorkingSetBytes = $workingSet
            PrivateBytes = $privateBytes
            Handles = $handles
            Threads = $threads
            Gdi = $gdi
            User = $user
            Visible = $visible
            Status = $state
            SampleMs = ($targetClock.Elapsed.TotalSeconds - $timestamp) * 1000
            CollectorPid = $collector.Id
            CollectorCpuSeconds = $collector.TotalProcessorTime.TotalSeconds
            MachineIdleTicks = $system.Item1
            MachineTotalTicks = $system.Item2
        }
    }; if ($invalid) { Write-Warning "$invalid invalid observations" } } |
        Export-Csv -LiteralPath $OutputPath -NoTypeInformation -UseQuotes AsNeeded
    if ((Import-Csv -LiteralPath $OutputPath).Status -ne 'Valid') {
        throw "Invalid observations retained in $OutputPath."
    }
}
finally {
    $target.Dispose()
    $collector.Dispose()
}
