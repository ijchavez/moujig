[CmdletBinding()]
param([Parameter(Mandatory)][string] $OutputDirectory)

$ErrorActionPreference = 'Stop'
$directory = (New-Item -ItemType Directory -Path $OutputDirectory).FullName
$artifacts = Join-Path $directory 'build'
$project = 'src/MouJig.Desktop/MouJig.Desktop.csproj'
$arguments = @('build', $project, '--configuration', 'Release', '--no-restore', '--artifacts-path', $artifacts,
    '--disable-build-servers', '-m:1', '-p:CopyRetryCount=2', '-p:CopyRetryDelayMilliseconds=100')
$controller = [Diagnostics.Process]::GetCurrentProcess()

function Write-Build([string] $LogName) {
    & dotnet @arguments | Out-File -LiteralPath (Join-Path $directory $LogName)
    $LASTEXITCODE
}

try {
    & dotnet restore $project --artifacts-path $artifacts |
        Out-File -LiteralPath (Join-Path $directory 'restore.log')
    if ($LASTEXITCODE -ne 0) { throw 'Isolated restore failed.' }
    if ((Write-Build 'initial.log') -ne 0) { throw 'Isolated baseline build failed.' }

    $target = Join-Path $artifacts 'bin/MouJig.Desktop/release/MouJig.exe'
    $apphost = Join-Path $artifacts 'obj/MouJig.Desktop/release/apphost.exe'
    if (-not (Test-Path -LiteralPath $target) -or -not (Test-Path -LiteralPath $apphost)) {
        throw 'The expected apphost files are unavailable.'
    }

    # Make the normal apphost copy eligible inside the disposable outputs.
    [IO.File]::SetLastWriteTimeUtc($apphost, [DateTime]::UtcNow)
    $hold = [IO.File]::Open($target, 'Open', 'Read', 'Read')
    try {
        $whileHeld = Write-Build 'held.log'
    }
    finally { $hold.Dispose() }
    $afterRelease = Write-Build 'released.log'
    [pscustomobject]@{
        Sha = (git rev-parse HEAD)
        HolderPid = $controller.Id
        Holder = 'PowerShell controller, FileStream with read sharing only'
        Target = $target
        Command = ('dotnet ' + ($arguments -join ' '))
        WhileHeldExitCode = $whileHeld
        AfterReleaseExitCode = $afterRelease
        Utc = [DateTimeOffset]::UtcNow.ToString('o')
    } | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $directory 'result.json')
    if ($afterRelease -ne 0) { throw 'The isolated build did not recover after release.' }
}
finally { $controller.Dispose() }
