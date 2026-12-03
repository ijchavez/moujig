# MouJig

A lightweight, open-source mouse jiggler and keep-awake utility for Windows.

**MouJig 0.1.0** implements the desktop shell, notification-area lifecycle, local settings, and the owner-approved R1.1 visual refinement. Select Mouse Jiggler for small cursor movements during eligible idle intervals or Keep Awake to request prevention of automatic system sleep with optional display retention. Windows determines the actual effect of each request. See the [desktop design](docs/design/MOUJIG_DESIGN_R1.md) and [session lifecycle](docs/architecture/SESSION_LIFECYCLE.md).

## Use MouJig

1. Select a mode and configure its options. MouJig always opens in **Stopped** and loads the selected options from the previous launch. The defaults are Mouse Jiggler, a 30-second interval, 2 px nominal movement, a 30-minute maximum duration, and display retention off.
2. Select **Start session** to activate the selected mode. The button changes to **Cancel startup** during startup and **Stop session** when the engine reports Running.
3. Select **Stop session** or close the window and confirm stopping the session. MouJig waits for cleanup. If cleanup fails, it shows the error and requires a separate decision before exiting.

Minimize sends the window to the notification area by default. Turn this preference off to minimize to the taskbar. Both preserve the session and keep the tray commands available. Double-click the MouJig icon or select **Open MouJig** to restore it. The **X** and tray **Exit** share the same close confirmation and cleanup. Relaunching MouJig in the same Windows user session restores the existing window.

Open **Settings** from the window or tray when the engine can accept a new session. Save applies the selected behavior and shortcut. Appearance takes effect the next time MouJig opens. **Restore defaults** previews the default values, including session options, until you select **Save settings**. **Cancel** discards the draft. Launch with Windows and the Start/Stop shortcut are off by default. The default shortcut candidate is **Ctrl + Alt + J**.

Open **About MouJig** from the window or tray to view the installed version, license and source link.

MouJig stores preferences in `%LOCALAPPDATA%\MouJig\settings.json`. A corrupt or invalid file falls back to defaults. To recover, use **Restore defaults** and **Save settings** to keep a copy of the original. An unsupported schema is preserved and requires a compatible version. When another Windows session saves first, reopen MouJig before making further changes. [Persistence and recovery](docs/adr/ADR-011-local-preferences.md)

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

Development tests use doubles for Windows input and power operations and check the native signatures structurally. MJ-H01.4 passed all 16 essential native cases on the documented Windows host. Four additional hardware and disruptive cases are deferred to H03. The H02.1 shell has a separate stopped-state smoke check and a validation plan for native activation through the UI. [Native evidence](docs/testing/NATIVE_VALIDATION_MATRIX.md) · [Desktop test strategy](docs/testing/TEST_STRATEGY.md#mj-h021-desktop-verification)

## Privacy and licensing

MouJig runs offline as a standard user. Its product requirements prohibit accounts, ads, telemetry, personal data collection and runtime network access. The repository link opens in the default browser on explicit activation. The local file contains preferences only, and every launch begins in **Stopped**. See the [privacy decision](docs/adr/ADR-005-offline-first-and-privacy.md).

The project uses the MIT license. See [LICENSE](LICENSE) and [Contributing](CONTRIBUTING.md).
