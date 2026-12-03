# MJ-H02.5 desktop integration matrix

The review starts at `ff91a9f5b9bd0f376dce6c049be47ab40a6069f7`, the PR #10 merge on `main`. The [baseline Windows CI](https://github.com/ijchavez/moujig/actions/runs/46974558969) succeeded. The [post-release backlog](https://github.com/ijchavez/moujig/issues/8) preserves the scope boundary.

## Expected dialog and command behavior

| Context | Window, tray, shortcut and restoration |
| --- | --- |
| Settings open | MainForm is modal-disabled. Tray Start and an enabled shortcut cannot start a session. Repeating Settings or requesting About activates the existing Settings dialog. Cancel discards the draft. |
| Settings save or confirmation pending | MainForm close and tray Exit yield to the active dialog. Settings cannot close while its save is pending. A confirmation must receive a decision before its parent proceeds. |
| About open | Opening and closing it leave the session unchanged. The main window's controls are unavailable while modal. The tray and enabled shortcut still route an available Stop through the shared command. Restore and repeated requests for Settings or About activate the existing About dialog. |
| Close confirmation or cleanup pending | X and tray Exit share the close path. Repeated close and session commands cannot bypass the pending decision or cleanup. Declining the confirmation returns control to the current session or fault. |
| Restore with a dialog open | Restore makes MainForm visible and requests activation of the active Settings or About dialog. Windows arbitrates foreground focus. The secondary launch can acknowledge restoration without promising foreground keyboard focus. |

These expectations follow the [Desktop UX contract](../design/DESKTOP_UX_CONTRACT.md), [single-instance ADR](../adr/ADR-010-single-instance-and-desktop-lifetime.md) and [shortcut ADR](../adr/ADR-013-global-shortcut.md).

## Cross-surface scenarios

| ID | Scenario | Evidence and result |
| --- | --- | --- |
| DI-01 | Start from MainForm and stop from the tray. Start from the tray and stop through the hotkey handler. Observe the same state, captured options, locking and release. Reject stale commands and concurrent admission. | PASS in the managed WinForms probe. A 10-second interval was captured, the read-only value matched, and the same editor returned after Stop. A virtual clock advanced to 17 seconds. Stale Start, Stop and registration ID were ignored. Three accepted sessions produced three starts and three cleanups. Existing admission tests cover competing starts. |
| DI-02 | Exercise Settings and About modal behavior, including tray and hotkey dispatch, restoration, Cancel, a pending save and Exit. | PASS in the managed WinForms probe. Settings blocked a tray and hotkey Start. Repeat requests and restore retained one focused modal. Cancel preserved the previous preferences. Tray and matching hotkey Stop each ended a session while About remained open. A gated save kept Settings and MainForm open across close requests. Tray Exit completed after the save. Existing managed close tests cover cancellation, reentrancy and cleanup confirmation. |
| DI-03 | Save valid preferences in an isolated Release launch, minimize and restore, close normally, relaunch, and verify the values and Stopped. | PASS in the Release smoke. Saved taskbar minimize, restored via the second-launch path, closed normally, and saw the recovered option and Stopped after relaunch. The real owner preferences and startup entry remained absent. |
| DI-04 | Review owners and disposal, and launch a second Release while the primary is hidden. Verify restore acknowledgement, primary identity, normal exit and a fresh launch. | PASS by source review, the Release smoke and the IPC tests. The hidden window returned in the same process, the secondary exited with code 0, and the primary exited normally. The secondary branch returns before engine or tray composition. [Prior native smoke](../delivery/mj-h02-2/DELIVERY_REPORT.md) |
| REV-26 | Observe Narrator speech for control names, status transitions, locked values, errors, modal focus and elapsed-time silence. | Open with partial speech evidence. Stopped, Faulted, the session error and selected control names were observed in the Narrator speech recap. [Visual matrix](VISUAL_ACCESSIBILITY_MATRIX.md#h025-accessibility-follow-up) |
| REV-27 | Observe Stopped and managed Running icons against the actual light Explorer notification area with apps kept dark. | OWNER PASS. The owner directly confirmed that both states were identifiable on the light Explorer tray. The original Dark app and shell settings were verified afterward. [Visual matrix](VISUAL_ACCESSIBILITY_MATRIX.md#h025-accessibility-follow-up) |

Managed diagnostics exercise in-process WinForms handlers with strategy and hotkey doubles. Release smoke checks the distributed program entry point while Stopped. Direct owner confirmation and native observations retain their original scope. The H02.4 dark Explorer confirmation remains OWNER PASS 8/8. [Owner evidence](../delivery/mj-h02-4/DELIVERY_REPORT.md#confirmación-directa-del-propietario)

## Resource ownership review

| Resource | Owner and release path |
| --- | --- |
| SessionEngine and strategy | The primary composes one engine and one DesktopSession. The engine owns each admitted strategy, cancellation and timing. Coordinated Stop and close await cleanup, with a separate decision for unresolved cleanup. |
| MainForm and timers | Program owns the primary form. Its component container owns the presentation timer and the debounced save timer. The normal close path awaits pending preferences writes. |
| SettingsForm and AboutForm | MainForm keeps one active modal reference and disposes each dialog when its modal scope ends. Each dialog disposes its own custom font. |
| NotifyIcon, menu, tray icons and SystemEvents | SessionTray owns the native notification icon and context menu, caches independent icon instances, and removes its MainForm and SystemEvents subscriptions before disposal. A queued palette refresh checks disposal. |
| HotkeyWindow | MainForm owns the message-only window. Disposal releases known registrations and destroys the handle. Hotkey matching uses the active registration ID and chord. |
| RestoreChannel and mutex | Program owns both. The STA thread owns the user/session mutex. The listening task owns the pipe, and disposal cancels and joins it after the message loop. The mutex leaves scope after the other primary resources. |
| Main window graphics | Program owns the application icon. MainForm owns the action bitmap and custom fonts. Paint helpers scope temporary drawing resources. |

The managed probe uses a matching message and an invalid registration ID against the hotkey handler with registration doubles. The Release smoke uses ordinary same-user, same-session IPC. The structural and component tests cover the ACL, session validator, bounded acknowledgement and disposal. [IPC design](../adr/ADR-010-single-instance-and-desktop-lifetime.md) · [Shortcut design](../adr/ADR-013-global-shortcut.md)
