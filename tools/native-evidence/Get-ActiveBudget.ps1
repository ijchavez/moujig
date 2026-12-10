function Get-ActiveBudget {
    param(
        [long] $ArmedTick,
        [long] $EndTick,
        [long] $Frequency,
        [object[]] $Samples,
        [bool] $ProcessExited
    )

    $intervals = [Collections.Generic.List[object]]::new()
    $activeTicks = 0L
    if ($ArmedTick) {
        $lastRead = $lastStopped = $ArmedTick
        $start = 0L
        $maxGap = 0.3 * $Frequency
        foreach ($row in $Samples) {
            if ($row.tick -lt $ArmedTick -or $row.tick -gt $EndTick) { continue }
            if (-not $start -and (-not $row.data.stopped -or $row.tick - $lastRead -gt $maxGap)) {
                $start = $lastStopped
            }
            if ($row.data.stopped) {
                if ($start) {
                    $intervals.Add(@{ startTick = $start; endTick = $row.tick; ending = 'Stopped' })
                    $activeTicks += $row.tick - $start
                    $start = 0L
                }
                $lastStopped = [Math]::Max($ArmedTick, [long]$row.data.sampleStart)
            }
            $lastRead = $row.tick
        }

        # An observer gap can hide an admission. Charge it from the last stable bound.
        if (-not $start -and ($lastRead -eq $ArmedTick -or $EndTick - $lastRead -gt $maxGap)) {
            $start = $lastStopped
        }
        if ($start) {
            $ending = if ($ProcessExited) { 'Process exit' } else { 'Open at observation limit' }
            $intervals.Add(@{ startTick = $start; endTick = $EndTick; ending = $ending })
            $activeTicks += $EndTick - $start
        }
    }

    [pscustomobject]@{ seconds = $activeTicks / $Frequency; intervals = $intervals.ToArray() }
}
