# MouJig

A lightweight, open-source mouse jiggler and keep-awake utility for Windows.

MouJig is at **MJ-H01.1, version 0.1.0**. The managed session engine handles start, stop, expiration, and cleanup. The WinForms shell still shows its bootstrap status. Both native modes and UI wiring remain planned. See the [session lifecycle](docs/architecture/SESSION_LIFECYCLE.md).

## Planned features

- **Mouse Jiggler** generates small, explicitly authorized cursor movements through supported Windows APIs.
- **Keep Awake** temporarily requests that Windows stay awake, with optional display retention and no cursor movement.
- Sessions start stopped. Controls, duration limits, local preferences, keyboard shortcuts, and optional startup are planned. Windows startup will default to off.

Windows 11 x64 is the initial validation platform. Windows 10 compatibility will be reviewed against Microsoft's supported configurations. MouJig makes no claim about presence or availability in other applications. Use it in accordance with applicable workplace, device, and security policies. See the [product vision](docs/architecture/PRODUCT_VISION.md) and [roadmap through 1.0.0](docs/architecture/ROADMAP.md).

## Build and test

Use Windows x64, Git, and a stable **.NET 10 SDK** compatible with `global.json`, starting at **10.0.404**. The shell requires the .NET 10 Desktop Runtime, which comes with the SDK. Visual Studio with the .NET desktop development workload is optional for CLI work and provides the WinForms designer. The stack uses C# 14, WinForms, MSBuild, NuGet, xUnit, and GitHub Actions.

Run these commands from the repository root in PowerShell.

```powershell
dotnet --version
dotnet restore MouJig.slnx
dotnet build MouJig.slnx --configuration Release --no-restore
dotnet test MouJig.slnx --configuration Release --no-build --logger 'trx;LogFileName=moujig.trx' --results-directory TestResults
& .\scripts\Test-TrxResult.ps1 -Path .\TestResults\moujig.trx
dotnet format MouJig.slnx --verify-no-changes --no-restore
dotnet run --project src/MouJig.Desktop/MouJig.Desktop.csproj --configuration Release --no-build
```

If the shell cannot find `dotnet`, invoke the installed x64 CLI with `& 'C:\Program Files\dotnet\dotnet.exe'` in place of `dotnet`. The first restore may access NuGet for test packages. See the [.NET 10 SDK downloads](https://dotnet.microsoft.com/en-us/download/dotnet/10.0).

## Privacy and licensing

MouJig runs offline. Its product requirements prohibit accounts, ads, telemetry, personal data collection, runtime network access, and administrator privileges. The H00 shell has no preferences to persist. Future preferences will be stored locally. See the [architecture decisions](docs/adr/ADR-005-offline-first-and-privacy.md).

The project uses the MIT license. See [LICENSE](LICENSE) and [Contributing](CONTRIBUTING.md).
