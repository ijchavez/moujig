param([Parameter(Mandatory)][string] $TrialDirectory)

$ErrorActionPreference = 'Stop'
$sample = Join-Path $PSScriptRoot '../performance/Measure-Process.ps1'
Add-Type -Path (Join-Path $PSScriptRoot '../performance/WindowMetrics.cs')
$trial = Get-Content -Raw -LiteralPath (Join-Path $TrialDirectory 'identity.json') | ConvertFrom-Json
$clock = [Diagnostics.Stopwatch]::StartNew()
New-Item -ItemType File -Path (Join-Path $TrialDirectory 'collector-ready') | Out-Null

try {
    while (-not (Test-Path -LiteralPath (Join-Path $TrialDirectory 'running.json'))) {
        if ($clock.Elapsed.TotalSeconds -ge 60 -or (Test-Path -LiteralPath (Join-Path $TrialDirectory 'close-requested'))) { return }
        Start-Sleep -Milliseconds 20
    }
    & $sample -ProcessId $trial.pid -WindowHandle $trial.window -Scenario $trial.name `
        -OutputPath (Join-Path $TrialDirectory 'samples.csv') -WarmupSeconds 10 -MeasureSeconds 65 -Visibility $trial.visibility
    New-Item -ItemType File -Path (Join-Path $TrialDirectory 'collector-done') | Out-Null
}
catch {
    $_ | Out-String | Set-Content -LiteralPath (Join-Path $TrialDirectory 'collector-error')
    throw
}
