# MouJig Desktop UI freeze for R1.1

The owner explicitly approved the R1.1 functional and visual freeze for MouJig 1.0 after completing MJ-H02.5. PR #11 was merged into `main` with merge commit `3e5b5105566863d5ab3eeb54fcf0cd6d97622c42`. Its post-merge Windows CI passed. [PR #11](https://github.com/ijchavez/moujig/pull/11) · [Post-merge CI](https://github.com/ijchavez/moujig/actions/runs/47110592052)

DI-01 through DI-04 passed, and REV-26 and REV-27 closed in the [desktop integration review](../testing/DESKTOP_INTEGRATION_MATRIX.md). The [approved R1](MOUJIG_DESIGN_R1.md), [design tokens](DESIGN_TOKENS.md), and [original brand kit](brand/r1/README.md) define the visual baseline. A frozen UI can receive scoped defect fixes with evidence. Additional functionality requires new owner authorization. [Post-1.0 backlog](https://github.com/ijchavez/moujig/issues/8)

## Windows and navigation

| Surface | Navigation and responsibilities |
| --- | --- |
| MainForm | Native title bar, identity, state and elapsed time, mode and options, session action, conditional error panel, Settings, About and footer repository link. Content can scroll with action and footer available. |
| Settings | Modal from MainForm or tray when admission is available. Sections cover appearance, behavior, shortcut and privacy. Save applies the draft, Cancel discards it, and Restore defaults requires confirmation and an explicit save. |
| About MouJig | Modal from MainForm or tray, including during Running. Shows version, license, privacy and source link. Close returns to MainForm. The source link opens the browser on explicit activation. |
| Session error details | A read-only technical details dialog reached from the visible session error. Close or Escape returns to the parent. |
| Confirmations and warnings | Owned Windows dialogs cover Exit during an active session, unconfirmed cleanup, restore defaults and preferences write errors. Launch and restoration failures can show a launch warning. |
| Notification area | State and mode, Open MouJig, current session action, Settings, About MouJig and Exit. Double-click restores. Explorer controls the visible area and overflow. |

The owner window is unavailable for normal input while Settings or About is modal. Restore requests activate the existing dialog when visible, subject to Windows foreground arbitration. Settings gates Start. While About is open the tray and an enabled global shortcut can still Stop an active session. [Modal routing](../testing/DESKTOP_INTEGRATION_MATRIX.md#expected-dialog-and-command-behavior)

## Session commands

| State | Main action and tray session command | Shortcut when enabled | Session editors and Settings |
| --- | --- | --- | --- |
| Stopped | Start session | Start | Editable and available |
| Starting | Cancel startup | Cancel startup | Locked and unavailable |
| Running | Stop session | Stop | Locked and unavailable |
| Stopping | Disabled | No command | Locked and unavailable |
| Faulted with slot released | Start session | Start | Editable and available |
| Faulted with slot retained | Session unavailable | No command | Locked and unavailable |

The shared admission gate applies while Settings is open or coordinated close is in progress. A session captures its options on Start. Locked values remain available in readable, read-only fields. State and surfaced errors have live regions. Elapsed time is available for inspection and has no live-region setting. Running indicates the engine state. Windows controls the practical power effect and the resulting mouse displacement. [UX contract](DESKTOP_UX_CONTRACT.md) · [Session lifecycle](../architecture/SESSION_LIFECYCLE.md)

## Stable names and accessibility observations

| Purpose | WinForms `Name` in code | Accessibility evidence |
| --- | --- | --- |
| Main window and session | `MainForm`, `SessionStatusLabel`, `ElapsedTimeLabel`, `SessionActionButton`, `SessionErrorLabel`, `errorDetails` | H02.5 Release exposed `MainForm`, `SessionStatusLabel` and `SessionActionButton` as provider IDs while Stopped. H02.4 recorded the elapsed label and state-specific UI. |
| Session editors | `ModeSelector`, `IntervalSelector`, `DisplacementSelector`, `DurationSelector`, `KeepDisplayOnCheckBox` | H02.5 Release exposed the first four provider IDs in Mouse Jiggler. H02.4 inspected the locked value fields. Their WinForms names append `Value` to the corresponding editor names. |
| Footer | `SettingsButton`, `AboutButton`, `repositoryLink` | H02.5 Release exposed those provider IDs on the MainForm. The nested hyperlink has its own provider element. |
| Settings | `SettingsForm`, `ThemeSelector`, `MinimizeToTrayCheckBox`, `LaunchWithWindowsCheckBox`, `EnableHotkeyCheckBox`, `HotkeyModifiersSelector`, `HotkeyKeySelector`, `RestoreDefaultsButton`, `CancelSettingsButton`, `SaveSettingsButton`, `SettingsErrorLabel` | H02.5 Release exposed provider IDs for the form, appearance and minimize controls, Save and Cancel. H02.4 records Settings accessibility observations for other visible states. |
| About | `AboutForm`, `AboutCloseButton`, `RepositoryLink` | H02.4 inspected provider IDs for About and its controls. |
| Tray | `TraySessionStatus`, `TrayOpen`, `TraySessionAction`, `TraySettings`, `TrayAbout`, `TrayExit` | WinForms item names. Explorer's icon and overflow expose their own Windows accessibility surfaces. |

Use the [control contract](DESKTOP_UX_CONTRACT.md) for code names and the [visual matrix](../testing/VISUAL_ACCESSIBILITY_MATRIX.md) for observed provider properties. Provider elements vary by control, state and host. REV-26 records the completed speech check separately.

## Preferences and appearance

| Preference | Default and behavior |
| --- | --- |
| Mode and mouse options | Mouse Jiggler, 30-second interval, 2 px nominal movement. Interval choices span 5 seconds through 5 minutes. Movement choices are 1–4 px. |
| Session duration and display | 30 minutes and Keep display on off. Choices include finite durations from 15 minutes to 8 hours and Until manually stopped. Keep Awake always requests system sleep prevention while the strategy owns the request. |
| Appearance | Follow Windows, with explicit Light and Dark alternatives. Appearance is applied at next launch. Windows high contrast takes precedence. |
| Desktop behavior | Minimize to tray on. Launch with Windows and the global shortcut off. The default shortcut candidate is Ctrl + Alt + J. |
| Persistence | Versioned local JSON holds validated preferences. The next process starts Stopped. Restore defaults previews the draft before Save. The [preferences ADR](../adr/ADR-011-local-preferences.md) defines recovery and write behavior. |

The Obsidian application icon and two sets of five tray icons are the eleven production ICOs. Each set covers Stopped, transition, Mouse Jiggler Running, Keep Awake Running and Faulted. Explorer shell appearance selects the tray palette. The application theme controls its own surfaces. Approved action glyphs pair play with Start and the square with Stop or Cancel startup. The source archive and provenance are recorded in the [R1 Brand Kit](brand/r1/README.md).

## Instance lifetime and close

The primary reserves the current user and Windows session before composing the engine, window and tray. The secondary sends one bounded Restore request and exits. Open MouJig, double-click and desktop IPC restore the existing placement. IPC restricts the account and Windows session and only carries Restore. MainForm X and tray Exit share the coordinated close path. Exit waits for session cleanup and pending preference writes, with a separate explicit decision when cleanup stays unconfirmed. [Lifetime ADR](../adr/ADR-010-single-instance-and-desktop-lifetime.md)

## Evidence and limitations

The [H02.4 matrix](../testing/VISUAL_ACCESSIBILITY_MATRIX.md) preserves effective DPI at 100%, 125%, 150% and 200%, real high contrast, Designer recovery and owner confirmation of the dark Explorer tray. The [H02.5 matrix](../testing/DESKTOP_INTEGRATION_MATRIX.md) records cross-surface verification and the current status of REV-26 and REV-27. Local diagnostic observations, Release smoke, owner confirmation and native evidence have different coverage. Foreground activation and notification icon placement remain under Windows control. Native Windows sign-in, timing, resource and hardware campaigns are in the [H03 inventory](../testing/TEST_STRATEGY.md#mj-h03-review-inventory).
