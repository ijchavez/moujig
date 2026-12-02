# Architecture

The solution declares four production projects. Application references Core for the managed session model. Infrastructure.Windows references Application and Core to implement the two Windows strategies. SDK-style projects implicitly compile source files present in each project directory.

| Project | Target framework | Responsibility |
| --- | --- | --- |
| `MouJig.Core` | `net10.0` | Immutable session options, mode and state enums, and session snapshots. |
| `MouJig.Application` | `net10.0` | Managed start and stop commands, elapsed time, deadlines, cancellation, strategy coordination, and cleanup. |
| `MouJig.Infrastructure.Windows` | `net10.0-windows` | Windows strategies, native handle ownership, IPC client session query, per-user startup registration and global shortcut registration. |
| `MouJig.Desktop` | `net10.0-windows` | WinForms windows and tray, session command coordination, instance admission, IPC, local preferences, and composition root. |
| `MouJig.UnitTests` | `net10.0-windows` | xUnit checks for project boundaries, managed sessions, Desktop coordination, native layouts and imports, and both Windows strategies with operation doubles. |

The arrows below are production project references.

```mermaid
flowchart TD
    Desktop["MouJig.Desktop"] --> Application["MouJig.Application"]
    Desktop --> Windows["MouJig.Infrastructure.Windows"]
    Desktop --> Core["MouJig.Core"]
    Application --> Core
    Windows --> Core
    Windows --> Application
```

Only Desktop enables `UseWindowsForms`. The x64 executable starts in `Program.Main` with `[STAThread]`, calls the SDK-generated `ApplicationConfiguration.Initialize()`, and runs `MainForm` on the WinForms message loop. `MainForm.Designer.cs` contains the control layout. `MainForm.cs` maps selections to immutable `SessionSettings` and renders state. A WinForms timer reads the current engine state for presentation. The message loop ends when the form closes.

## Session composition and ownership

`Program.Main` creates one `SessionEngine` for the lifetime of the window. `DesktopSession` coordinates command intent and closing on the UI thread and uses the injected constructors to prepare the requested strategy. Windows adapters own their native bindings and validated immutable options. The engine reserves the session slot before invoking strategies. `GetStatus()` reads the snapshot and slot availability under the same lock. Desktop uses that pair for rendering and the engine independently enforces admission.

For REV-08, Desktop uses the overload accepting `SessionOptions` and a prepared `ISessionStrategy`. The existing registry constructor and start command remain available for established callers. Passing a prepared strategy keeps mode-specific options in Infrastructure.Windows and lets the engine retain ownership after failed cleanup. See the [composition decision](../adr/ADR-009-desktop-session-composition.md) and [session lifecycle](SESSION_LIFECYCLE.md).

## Desktop and instance lifetime

`Program.Main` admits one process for the Windows user and session before constructing the desktop components. A secondary launch sends a bounded restoration request through a local pipe and exits. The primary dispatches restoration to the UI thread and reports when the existing form is visible. Windows controls foreground focus. [Instance and lifetime decision](../adr/ADR-010-single-instance-and-desktop-lifetime.md)

`MainForm` renders the engine snapshot for both surfaces and exposes the existing command path to `SessionTray`. The tray uses the form's current settings for Start. Its status icon follows the actual engine state and mode. A hidden window keeps its handle and timer. A notification-area Exit and the title-bar X both enter `FormClosing` and await coordinated cleanup.

## Preferences and Windows integrations

`Preferences` combines operational and general settings. `PreferencesStore` validates its versioned JSON envelope and stages writes behind a file lock shared by the user's Windows sessions. `PreferencesCoordinator` schedules operational writes and coordinates an explicit Settings save, with compensation if an integration or the final file commit fails. `SettingsForm` owns the draft. `MainForm` checks the engine's admission decision before opening it and flushes operational edits before normal Exit. [Persistence and recovery](../adr/ADR-011-local-preferences.md)

`StartupRegistration` owns the per-user entry. `GlobalHotkey` owns registration and release for a WinForms message window. Start and Stop from the shortcut take the same route as the tray and the main button. The selected appearance is applied before the main window is created. [Windows startup](../adr/ADR-012-windows-startup.md) · [Global shortcut](../adr/ADR-013-global-shortcut.md)
