# Architecture

The solution declares four production projects. Application references Core for the managed session model. Infrastructure.Windows references Application and Core to implement the two Windows strategies. SDK-style projects implicitly compile source files present in each project directory.

| Project | Target framework | Responsibility |
| --- | --- | --- |
| `MouJig.Core` | `net10.0` | Immutable session options, mode and state enums, and session snapshots. |
| `MouJig.Application` | `net10.0` | Managed start and stop commands, elapsed time, deadlines, cancellation, strategy coordination, and cleanup. |
| `MouJig.Infrastructure.Windows` | `net10.0-windows` | Strategy configuration, Windows mouse input and power request bindings, and native handle ownership. |
| `MouJig.Desktop` | `net10.0-windows` | WinForms shell and future presentation, tray integration and composition root. |
| `MouJig.UnitTests` | `net10.0-windows` | xUnit checks for project boundaries, managed session behavior, native layouts and imports, and both Windows strategies with operation doubles. |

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

Application defines the `ISessionStrategy` lifecycle contract and accepts a registry of strategies keyed by mode. A caller can register `MouseJigglerStrategy` for `SessionMode.MouseJiggler` and `KeepAwakeStrategy` for `SessionMode.KeepAwake`. Each strategy instance belongs to one engine. Application coordinates duration, cancellation, and cleanup. The Windows strategies own their separate bindings and options. The production shell still runs its bootstrap form. A future Desktop composition root can construct the registry and translate UI actions into engine calls. See the [session lifecycle](SESSION_LIFECYCLE.md), [ADR-003](../adr/ADR-003-pragmatic-modular-architecture.md), and [ADR-004](../adr/ADR-004-native-windows-integration.md).
