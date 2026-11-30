# Architecture

The solution declares four production projects. In MJ-H01.1, Application references Core for the managed session model and its engine. Desktop and Infrastructure.Windows have no engine references yet. SDK-style projects implicitly compile source files present in each project directory.

| Project | Target framework | Responsibility |
| --- | --- | --- |
| `MouJig.Core` | `net10.0` | Immutable session options, mode and state enums, and session snapshots. |
| `MouJig.Application` | `net10.0` | Managed start and stop commands, elapsed time, deadlines, cancellation, strategy coordination, and cleanup. |
| `MouJig.Infrastructure.Windows` | `net10.0-windows` | Future native input and power adapters and local preference storage. |
| `MouJig.Desktop` | `net10.0-windows` | WinForms shell and future presentation, tray integration and composition root. |
| `MouJig.UnitTests` | `net10.0` | xUnit checks for project boundaries and managed session behavior. |

The arrows below are allowed production references. Introduce an arrow as a `ProjectReference` when an actual caller requires it.

```mermaid
flowchart TD
    Desktop["MouJig.Desktop"] --> Application["MouJig.Application"]
    Desktop --> Windows["MouJig.Infrastructure.Windows"]
    Desktop --> Core["MouJig.Core"]
    Application --> Core
    Windows --> Core
    Windows --> Application
```

All projects use `Microsoft.NET.Sdk`. Only Desktop enables `UseWindowsForms`. The shell starts in `Program.Main` with `[STAThread]`, calls the SDK-generated `ApplicationConfiguration.Initialize()`, and runs `MainForm` on the WinForms message loop. `MainForm.Designer.cs` contains the control layout and `MainForm.cs` displays the version from assembly metadata. Closing the main form ends the message loop. The project targets x64 and sets its assembly name to `MouJig`.

Later, Desktop can compose dependencies manually at startup. Application defines the `ISessionStrategy` lifecycle contract and accepts a registry of strategies keyed by mode. No production strategy has been registered. Each mode owns its mechanism independently. Keep Awake must be usable without a cursor adapter. Application coordinates user intent and cleanup, while Windows adapters own native calls and the resources they acquire. Presenters or event handlers translate UI actions and display results. See the [managed session lifecycle](SESSION_LIFECYCLE.md), [ADR-003](../adr/ADR-003-pragmatic-modular-architecture.md) and [ADR-004](../adr/ADR-004-native-windows-integration.md).
