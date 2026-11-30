# Architecture

The solution declares four production projects. MJ-H00 contains one executable and three module project files prepared for later use. SDK-style projects implicitly compile source files present in each project directory. H00 uses no production `ProjectReference` entries because the shell has no use cases or adapters to compose.

| Project | Target framework | Responsibility |
| --- | --- | --- |
| `MouJig.Core` | `net10.0` | Future domain models, settings validation, session states and infrastructure-independent contracts. |
| `MouJig.Application` | `net10.0` | Future start and stop use cases, session lifecycle, scheduling, cancellation, and strategy coordination. |
| `MouJig.Infrastructure.Windows` | `net10.0-windows` | Future native input and power adapters and local preference storage. |
| `MouJig.Desktop` | `net10.0-windows` | WinForms shell and future presentation, tray integration and composition root. |
| `MouJig.UnitTests` | `net10.0` | xUnit checks against the project declarations and solution membership. |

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

Later, Desktop can compose dependencies manually at startup. Strategy is a candidate once both modes require the same lifecycle contract. Each mode owns its mechanism independently. Keep Awake must be usable without a cursor adapter. Application coordinates user intent and cleanup, while Windows adapters own native calls and the resources they acquire. Presenters or event handlers translate UI actions and display results. See [ADR-003](../adr/ADR-003-pragmatic-modular-architecture.md) and [ADR-004](../adr/ADR-004-native-windows-integration.md).
