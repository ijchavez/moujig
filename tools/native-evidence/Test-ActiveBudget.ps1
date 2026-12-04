param([Parameter(Mandatory)][string] $OutputPath)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Get-ActiveBudget.ps1')

function Sample([long] $readStart, [long] $readEnd, [string] $state) {
    @{ tick = $readEnd; data = @{ sampleStart = $readStart; stopped = $state -eq 'Stopped'; state = $state } }
}

$cases = @(
    @{ name = 'Unarmed Stopped smoke'; arm = 0; end = 1300; exited = $true; samples = @(Sample 1100 1110 'Stopped'); expected = 0; endings = @() },
    @{ name = 'Armed and remained Stopped'; arm = 1000; end = 1300; exited = $true; samples = @(Sample 1050 1060 'Stopped'); expected = 0; endings = @() },
    @{ name = 'Confirmed Stop followed by PID-alive observations'; arm = 1000; end = 2700; exited = $true; samples = @(
        (Sample 1030 1040 'Stopped'), (Sample 1080 1090 'Starting'), (Sample 1200 1210 'Running'),
        (Sample 2200 2210 'Stopped'), (Sample 2460 2470 'Stopped')); expected = 1.180; endings = @('Stopped') },
    @{ name = 'Startup observed, Running absent, then process exit'; arm = 1000; end = 3100; exited = $true; samples = @(
        (Sample 1010 1020 'Stopped'), (Sample 1050 1060 'Starting')); expected = 2.090; endings = @('Process exit') },
    @{ name = 'Running observed, cleanup inconclusive until exit'; arm = 1000; end = 5050; exited = $true; samples = @(
        (Sample 1020 1030 'Stopped'), (Sample 1070 1080 'Running'), (Sample 4500 4510 'Stopping')); expected = 4.030; endings = @('Process exit') },
    @{ name = 'Observer lost after arming'; arm = 1000; end = 3100; exited = $true; samples = @(); expected = 2.100; endings = @('Process exit') },
    @{ name = 'Two admissions in one PID'; arm = 1000; end = 2900; exited = $true; samples = @(
        (Sample 1010 1020 'Stopped'), (Sample 1050 1060 'Running'), (Sample 1250 1260 'Stopped'),
        (Sample 1500 1510 'Stopped'), (Sample 1600 1610 'Starting'), (Sample 2700 2710 'Running')); expected = 1.650; endings = @('Stopped', 'Process exit') },
    @{ name = 'Gap between Stopped observations'; arm = 1000; end = 2010; exited = $true; samples = @(
        (Sample 1010 1020 'Stopped'), (Sample 1800 1810 'Stopped')); expected = 0.800; endings = @('Stopped') },
    @{ name = 'Process still alive with no confirmed Stop'; arm = 1000; end = 2500; exited = $false; samples = @(
        (Sample 1010 1020 'Stopped'), (Sample 1050 1060 'Running')); expected = 1.490; endings = @('Open at observation limit') }
)

$rows = foreach ($case in $cases) {
    $budget = Get-ActiveBudget -ArmedTick $case.arm -EndTick $case.end -Frequency 1000 -Samples $case.samples -ProcessExited $case.exited
    if ($budget.seconds -ne $case.expected -or ($budget.intervals.ending -join ',') -ne ($case.endings -join ',')) {
        throw "Unexpected budget result for $($case.name): $($budget | ConvertTo-Json -Depth 4 -Compress)"
    }
    [pscustomobject]@{ case = $case.name; activeSeconds = $budget.seconds; intervals = $budget.intervals }
}
[pscustomobject]@{ fixture = 'synthetic watchdog state traces'; frequency = 1000; results = $rows } |
    ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $OutputPath
"Passed $($rows.Count) active budget fixture cases without starting MouJig."
