# Desktop UX contract

The standard Windows title bar identifies MouJig. The initial window aims for roughly 380 × 540 logical units at 100% scaling. Let native controls and text determine required space. Maintain consistent layout between the two modes, use keyboard navigation and visible focus, and expose descriptive accessible names.

| Control | Options and initial value |
| --- | --- |
| Mode | **Mouse Jiggler**, Keep Awake |
| Mouse interval | 5, 10, 15, **30**, or 60 seconds, 2 or 5 minutes |
| Nominal movement | 1, **2**, 3 or 4 px. Help explains Windows can vary actual movement. |
| Keep display on | Unchecked. The system request is always included. |
| Maximum duration | 15 or **30** minutes, 1, 2, 4 or 8 hours, or Until manually stopped (`null`) |

Mouse Jiggler description: “Small cursor movements during eligible idle intervals.” Keep Awake description: “Requests prevention of automatic system sleep.” Running represents a managed session. Windows controls actual sleep behavior and the eligible mouse intervals can produce no movement.

| Engine state | Configuration | Primary action |
| --- | --- | --- |
| Stopped | Editable | Start session |
| Starting | Locked | Cancel startup |
| Running | Locked | Stop session |
| Stopping | Locked | Stopping… (disabled) |
| Faulted with slot released | Editable | Start session |
| Faulted with slot retained | Locked | Session unavailable (disabled) |

Open in Stopped. Poll the engine for presentation only. Display elapsed hours beyond 24 without wrapping. Announce state changes and newly surfaced errors through live regions. The elapsed label remains available to inspect as time changes. Locked options show their current values in read-only fields. Start uses a play glyph and the accent palette. Stop and Cancel startup use a square glyph and the stop palette. The session action and footer stay visible when the content needs to scroll. Only the engine can confirm admission, startup, completion or release. Capture the selected options for each accepted session. [Session lifecycle](../architecture/SESSION_LIFECYCLE.md)

Minimize hides the window to the notification area by default. Disabling the preference uses taskbar minimize. In both cases the existing settings and session remain in place. Double-click the icon or select **Open MouJig** to restore the same window. A second launch in the same Windows user session requests the same restoration. The tray menu shows the current state and mode, **Open MouJig**, the current session action, **Settings**, **About MouJig**, and **Exit**. Windows controls the icon's placement in the visible notification area or its overflow.

Closing with X and selecting Exit both ask whether to cancel closing or stop and exit when a session is active or in transition. Restore a hidden window before showing either confirmation or a cleanup warning. Await cleanup before closing. If cleanup fails, retain the failed state and offer a separate explicit decision to exit with a warning.

## Settings

The window and tray open the same modal Settings dialog when admission is available. It groups appearance, behavior, keyboard shortcut, and privacy. **Save settings** commits the draft. **Cancel** discards it. **Restore defaults** previews the defaults for this dialog and for session options, with a separate save to apply them. Pending edits block Start. When cleanup retains the engine slot, Settings stays disabled.

**Follow Windows**, **Light**, and **Dark** take effect on the next launch. The optional Windows startup entry and shortcut are off by default. The candidate shortcut is **Ctrl + Alt + J**. An unavailable shortcut or startup entry shows a message. Settings shows the local-storage and privacy disclosures. [Implementation decisions](../architecture/ARCHITECTURE.md#preferences-and-windows-integrations)

## About and accessibility

About opens from the window or tray and can be closed independently of the running session. The repository opens in the default browser on explicit activation. The app uses PerMonitorV2 and WinForms DPI autoscaling. Settings and About keep their modal actions available when their content scrolls.

| Purpose | WinForms `Name` |
| --- | --- |
| Window | `MainForm` |
| Status and elapsed time | `SessionStatusLabel`, `ElapsedTimeLabel` |
| Mode | `ModeSelector` |
| Interval and movement | `IntervalSelector`, `DisplacementSelector` |
| Maximum duration | `DurationSelector` |
| Display retention | `KeepDisplayOnCheckBox` |
| Main action and error | `SessionActionButton`, `SessionErrorLabel` |
| Settings entry points | `SettingsButton`, `TraySettings` |
| About entry points | `AboutButton`, `TrayAbout` |
| About dialog and actions | `AboutForm`, `AboutCloseButton`, `RepositoryLink` |
| Main footer repository link | `repositoryLink` |
| Dialog and appearance | `SettingsForm`, `ThemeSelector` |
| Behavior | `MinimizeToTrayCheckBox`, `LaunchWithWindowsCheckBox` |
| Shortcut | `EnableHotkeyCheckBox`, `HotkeyModifiersSelector`, `HotkeyKeySelector` |
| Actions and error | `SaveSettingsButton`, `CancelSettingsButton`, `RestoreDefaultsButton`, `SettingsErrorLabel` |

`Name` identifies the controls in code. When an editor is locked, its read-only counterpart appends `Value` to the editor's name. See the [acceptance matrix](../testing/VISUAL_ACCESSIBILITY_MATRIX.md) for properties observed through accessibility inspection.
