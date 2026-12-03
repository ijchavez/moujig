[CmdletBinding()]
param(
    [Parameter(Mandatory)][int] $ProcessId,
    [Parameter(Mandatory)][long] $WindowHandle,
    [Parameter(Mandatory)][string] $Directory
)

$ErrorActionPreference = 'Stop'
[Globalization.CultureInfo]::CurrentCulture = [Globalization.CultureInfo]::InvariantCulture
Add-Type -Path (Join-Path $PSScriptRoot 'WindowMetrics.cs')
$target = [Diagnostics.Process]::GetProcessById($ProcessId)
$collector = [Diagnostics.Process]::GetCurrentProcess()
$handle = $target.Handle
$window = [IntPtr]$WindowHandle
$index = 1
$clock = [Diagnostics.Stopwatch]::StartNew()
$output = Join-Path $Directory 'checkpoints.csv'
try {
    while (-not (Test-Path -LiteralPath (Join-Path $Directory 'finished.json'))) {
        $name = 'sample-{0:D3}' -f $index
        $path = Join-Path $Directory "$name.json"
        if (-not (Test-Path -LiteralPath $path)) {
            if ($target.HasExited -or $clock.Elapsed.TotalSeconds -gt 150) {
                throw 'The managed probe exited or exceeded its budget before finishing.'
            }
            Start-Sleep -Milliseconds 20
            continue
        }

        if ([MouJig.Diagnostics.WindowMetrics]::Owner($window) -ne $ProcessId) {
            throw 'The diagnostic window is unavailable.'
        }
        $request = Get-Content -LiteralPath $path -Raw | ConvertFrom-Json
        $target.Refresh()
        $gdi = [MouJig.Diagnostics.WindowMetrics]::GetGuiObjects($handle, 0)
        $user = [MouJig.Diagnostics.WindowMetrics]::GetGuiObjects($handle, 1)
        if ($gdi -le 0 -or $user -le 0) { throw 'The resource counters were unavailable.' }
        [pscustomobject]@{
            Checkpoint = $index
            Case = $request.Name
            Iteration = $request.Iteration
            Phase = $request.Phase
            State = $request.State
            Pid = $ProcessId
            CollectorPid = $collector.Id
            Utc = [DateTimeOffset]::UtcNow.ToString('o')
            CpuSeconds = $target.TotalProcessorTime.TotalSeconds
            WorkingSetBytes = $target.WorkingSet64
            PrivateBytes = $target.PrivateMemorySize64
            Handles = $target.HandleCount
            Threads = $target.Threads.Count
            Gdi = $gdi
            User = $user
        } | Export-Csv -LiteralPath $output -Append -NoTypeInformation -UseQuotes AsNeeded
        New-Item -ItemType File -Path (Join-Path $Directory "$name.ack") | Out-Null
        $index++
    }
}
finally {
    $target.Dispose()
    $collector.Dispose()
}
