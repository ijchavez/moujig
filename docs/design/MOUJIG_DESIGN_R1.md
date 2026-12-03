# MouJig design R1

**Status** `APPROVED_BY_OWNER_DESIGN_R1`

The owner approved the eight decisions consolidated here in the MJ-H02.0 / MJ-H02.1 delivery brief. The approved implementation baseline is [`54fd7e4`](https://github.com/ijchavez/moujig/commit/54fd7e49703bf475125f478f09ef502b0630d265). The design direction is **MouJig Fluent Utility**, a compact Windows utility with a native title bar, Segoe UI and minimal line icons. The product name is **MouJig** and the tagline is **Move less. Stay awake.** The product runs offline without decorative animation, ads, telemetry or accounts.

| Decision | Approved direction |
| --- | --- |
| Identity | MouJig, the approved tagline, and the mouse-and-arrows mark. |
| Visual system | Windows-inspired chrome and controls, Segoe UI, semantic states, and the approved light and dark palettes. |
| Main window | Identity, session status, mode, mode controls, duration, primary action, conditional error area, and footer. |
| Mouse Jiggler | Idle-eligible cursor movements with bounded interval and nominal displacement. |
| Keep Awake | A system sleep prevention request with optional display retention. |
| Session workflow | Explicit Start, startup cancellation, Stop, elapsed time, visible faults, and coordinated close. |
| Tray and lifecycle | State and mode icons, explicit Exit, restore, single instance, and safeguards against accidentally hiding an active session. |
| Settings | Local preferences, Follow Windows as the default, opt-in Windows startup and global shortcut, and restore defaults. |

The [vector reference](moujig-logo-r1.svg) uses a 100 × 100 viewBox. The outline and divider use the theme text color. The wheel and arrows use the accent. The reference shows the dark palette. Small ICO and tray adaptations belong to later desktop milestones.

## Milestone boundaries

| Stage | Scope |
| --- | --- |
| H02.0 | Record the approved identity, tokens, UX contract, wireframes, and deferred behavior. |
| H02.1 | Functional main window with per-session settings, real states and errors, an initial system appearance, and safe close. Minimize uses standard Windows behavior. |
| H02.2 | `NotifyIcon`, state and mode icons, minimize to tray by default, double-click restore, and single instance. The tray menu contains Open MouJig, Start/Stop, Settings, About and Exit as their commands become available. Exit waits for cleanup. Closing with X must account for active sessions. |
| H02.3 | Separate Settings window, local JSON for general and operational preferences, optional Windows startup and global shortcut both off by default, and Restore defaults. Launch always starts stopped. |
| H02.4 | Finish Follow Windows, Light and Dark, final iconography, About, scaling and DPI checks, accessibility, and visual review against R1. |
| H02.5 | Validate the integration of the existing desktop surfaces, close the two outstanding accessibility scenarios, and prepare the R1.1 freeze. |

See the [tokens](DESIGN_TOKENS.md), [desktop UX contract](DESKTOP_UX_CONTRACT.md), and [wireframes](WIREFRAMES.md).

## Owner-approved R1.1 refinement

MJ-H02.4 retains the R1 identity and refines its WinForms presentation. MainForm gives the current state prominence and keeps the session action and footer visible while the configuration scrolls as needed. Locked values remain available as read-only text. Settings uses section headings and keeps the draft actions visible. About presents the version, license, privacy statement and source link.

The owner approved the R1.1 refinement for desktop integration at the PR #10 merge. Release captures show how Windows renders the native controls, window chrome and themes on the tested host. REV-26 and REV-27 remain part of the H02.5 acceptance decision and the final freeze requires owner review. [Visual and accessibility matrix](../testing/VISUAL_ACCESSIBILITY_MATRIX.md) · [Freeze review](DESKTOP_UI_FREEZE_R1_1.md)
