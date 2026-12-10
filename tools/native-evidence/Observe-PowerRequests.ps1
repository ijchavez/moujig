param(
    [Parameter(Mandatory)][string] $Executable,
    [Parameter(Mandatory)][string] $OutputDirectory
)

$ErrorActionPreference = 'Stop'
$identity = [Security.Principal.WindowsIdentity]::GetCurrent()
$principal = [Security.Principal.WindowsPrincipal]::new($identity)
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    throw 'Use the separate elevated diagnostic console.'
}

# powercfg can report executables with an NT device path instead of a drive letter.
Add-Type -TypeDefinition @'
using System.Runtime.InteropServices;
using System.Text;
public static class PowerPath
{
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    public static extern uint QueryDosDevice(string deviceName, StringBuilder target, int length);
}
'@
$exe = (Resolve-Path -LiteralPath $Executable).Path
$drive = [IO.Path]::GetPathRoot($exe).TrimEnd('\')
$device = [Text.StringBuilder]::new(1024)
if (-not [PowerPath]::QueryDosDevice($drive, $device, $device.Capacity)) { throw 'Could not resolve NT device path' }
$ownPaths = @($exe, ($device.ToString().Split([char]0)[0] + $exe.Substring($drive.Length)))
$session = (Get-Process -Id $PID).SessionId
$powercfg = Join-Path $env:SystemRoot 'System32/powercfg.exe'
$clock = [Diagnostics.Stopwatch]::StartNew()
$readyPath = Join-Path $OutputDirectory 'power-ready.json'
$stopPath = Join-Path $OutputDirectory 'power-stop'
$timeline = Join-Path $OutputDirectory 'power.jsonl'

try {
    while ($clock.Elapsed.TotalMinutes -lt 18 -and -not (Test-Path -LiteralPath $stopPath)) {
        $utc = [DateTimeOffset]::UtcNow.ToString('o')
        $start = [Diagnostics.Stopwatch]::GetTimestamp()
        $lines = & $powercfg /requests 2>&1
        $exitCode = $LASTEXITCODE
        $end = [Diagnostics.Stopwatch]::GetTimestamp()
        $completed = [DateTimeOffset]::UtcNow.ToString('o')
        $own = [Collections.Generic.List[object]]::new()
        $section = ''
        $sections = @{}
        $entry = $null
        foreach ($line in $lines) {
            $line = ([string]$line).Trim()
            if ($line -match '^(?<section>[A-Z][A-Z ]*):$') {
                $section = $Matches.section
                $sections[$section] = $true
                $entry = $null
            } elseif ($line -match '^\[\w+\]\s+(?<path>.+)$') {
                $entry = $null
                if ($Matches.path -in $ownPaths -and $section -in @('SYSTEM', 'DISPLAY')) {
                    $entry = @{ category = $section; expectedReason = $false }
                    $own.Add($entry)
                }
            } elseif ($entry -and $line -eq 'MouJig Keep Awake session') {
                $entry.expectedReason = $true
            }
        }
        $row = [ordered]@{
            utc = $utc; completedUtc = $completed; startTick = $start; endTick = $end
            observerPid = $PID; session = $session; exitCode = $exitCode
            parsed = $sections.ContainsKey('SYSTEM') -and $sections.ContainsKey('DISPLAY')
            requests = @($own.ToArray())
        }
        $json = $row | ConvertTo-Json -Depth 5 -Compress
        $json | Add-Content -LiteralPath $timeline
        if (-not (Test-Path -LiteralPath $readyPath)) {
            $json | Set-Content -LiteralPath "$readyPath.tmp"
            [IO.File]::Move("$readyPath.tmp", $readyPath)
        }
        if ($exitCode -ne 0 -or -not $row.parsed) { throw 'Read-only power request query could not be verified' }
        Start-Sleep -Milliseconds 700
    }
}
finally {
    [DateTimeOffset]::UtcNow.ToString('o') | Set-Content -LiteralPath (Join-Path $OutputDirectory 'power-finished')
}
