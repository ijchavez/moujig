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

Open in Stopped. Poll the engine for presentation only. Display elapsed hours beyond 24 without wrapping. Show friendly fault text and make diagnostic details available. Only the engine can confirm admission, startup, completion or release. Capture the selected options for each accepted session. [Session lifecycle](../architecture/SESSION_LIFECYCLE.md)

Minimize hides the window to the Windows notification area. Its existing settings and session remain in place. Double-click the icon or select **Open MouJig** to restore the same window. A second launch in the same Windows user session requests the same restoration. The menu shows the current state and mode, **Open MouJig**, the current session action, and **Exit**. Windows controls the icon's placement in the visible notification area or its overflow.

Closing with X and selecting Exit both ask whether to cancel closing or stop and exit when a session is active or in transition. Restore a hidden window before showing either confirmation or a cleanup warning. Await cleanup before closing. If cleanup fails, retain the failed state and offer a separate explicit decision to exit with a warning. Preferences and settings controls belong to later milestones.

| Purpose | WinForms `Name` |
| --- | --- |
| Window | `MainForm` |
| Status and elapsed time | `SessionStatusLabel`, `ElapsedTimeLabel` |
| Mode | `ModeSelector` |
| Interval and movement | `IntervalSelector`, `DisplacementSelector` |
| Maximum duration | `DurationSelector` |
| Display retention | `KeepDisplayOnCheckBox` |
| Main action and error | `SessionActionButton`, `SessionErrorLabel` |
| Settings (future) | `SettingsButton` |

`Name` identifies the controls in code. Determine actual UI Automation properties through inspection when the owner undertakes automation.
