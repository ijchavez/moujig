# MJ-H02.4 visual and accessibility acceptance

**Review status** `READY_FOR_OWNER_VISUAL_ACCESSIBILITY_MERGE`. [Direct owner confirmation](../delivery/mj-h02-4/DELIVERY_REPORT.md#confirmación-directa-del-propietario)

PASS means the stated criterion was observed or verified by the listed method. OWNER PASS means the owner directly confirmed the manual scenario. FAIL means an observed discrepancy remains. BLOCKED means the available surface or authorization prevented verification. NOT_EXECUTED means the check was outside this run. Calculated checks apply to application-owned colors. The matrix does not claim standards conformance.

## Observed in Windows

| Area | Criterion and conditions | Result | Evidence |
| --- | --- | --- | --- |
| R1 identity and layout | Mouse mark, tagline, native title bar and compact layout. Mouse Jiggler and Keep Awake at launch size in Dark and Light. | PASS | [R1 baseline](../delivery/mj-h02-4/baseline-main-stopped.jpg) · [Dark Mouse](../delivery/mj-h02-4/dark-mouse-stopped.jpg) · [Dark Awake](../delivery/mj-h02-4/dark-awake-stopped.jpg) · [Light Mouse](../delivery/mj-h02-4/light-mouse-stopped.jpg) · [Light Awake](../delivery/mj-h02-4/light-awake-stopped.jpg) |
| Settings | Four sections, visible confirmation actions, theme preference and disabled shortcut values in both themes. | PASS | [Dark](../delivery/mj-h02-4/dark-settings.jpg) · [Light](../delivery/mj-h02-4/light-settings.jpg) |
| About | Brand, assembly version, license, privacy statement, source link and Close visible in both themes. About opens and closes while Running with a managed test double. | PASS | [Dark](../delivery/mj-h02-4/dark-about.jpg) · [Light](../delivery/mj-h02-4/light-about.jpg) · [Delivery observations](../delivery/mj-h02-4/DELIVERY_REPORT.md) |
| Settings warnings | Invalid isolated JSON presents the complete recovery message in both themes. | PASS | [Dark](../delivery/mj-h02-4/diagnostic-dark-settings-error.jpg) · [Light](../delivery/mj-h02-4/diagnostic-light-settings-error.jpg) |
| Themes | Explicit Dark and Light rendered in Release. Follow Windows rendered using the current Windows app appearance. | PASS | [Follow Windows](../delivery/mj-h02-4/system-mouse-stopped.jpg) |
| Running and contrast | Red Stop, elapsed clock, readable locked values, Settings disabled and About available. Running uses a managed diagnostic strategy. | PASS | [Dark](../delivery/mj-h02-4/diagnostic-dark-running.jpg) · [Light](../delivery/mj-h02-4/diagnostic-light-running.jpg) |
| Transition and failure | Starting offers Cancel startup. Faulted shows a visible message and a keyboard-reachable details link. The themed details dialog opens and closes. | PASS | [Starting](../delivery/mj-h02-4/diagnostic-dark-starting.jpg) · [Faulted](../delivery/mj-h02-4/diagnostic-dark-fault.jpg) |
| Keyboard | MainForm mode mnemonic and arrow, Settings and About mnemonics, Tab to Stop, Space to Stop, Alt+F4 to Exit confirmation. Stop and Exit ran with managed strategies. | PASS | [Stop focus](../delivery/mj-h02-4/diagnostic-light-stop-focus.jpg) · [Exit confirmation](../delivery/mj-h02-4/diagnostic-exit-confirmation.jpg) |
| Control identifiers | Inspected live provider IDs for MainForm selectors, `SessionStatusLabel`, `ElapsedTimeLabel`, `SessionActionButton`, `AboutButton`, `AboutForm`, `AboutCloseButton`, `RepositoryLink`, Settings and locked option values. | PASS | [Control contract](../design/DESKTOP_UX_CONTRACT.md) |
| DPI 100% | Release windows inspected on Windows 11, with diagnostic `DeviceDpi=96`. | PASS | [Host observations](../delivery/mj-h02-4/DELIVERY_REPORT.md) |
| DPI 125% and monitor movement | MainForm moved between 96 and 120 DPI. MainForm, Settings and About were inspected at 120 DPI. | PASS | [MainForm](../delivery/mj-h02-4/diagnostic-125-main.jpg) · [Settings](../delivery/mj-h02-4/diagnostic-125-settings.jpg) · [About](../delivery/mj-h02-4/diagnostic-125-about.jpg) |
| DPI 150% | Effective 144 DPI on the primary display. Start and Stop completed with a managed strategy. Settings and About opened and closed, and both Exit confirmation choices were visible. | PASS | [Running](../delivery/mj-h02-4/closure-150-running.jpg) · [Settings](../delivery/mj-h02-4/closure-150-settings.jpg) · [About](../delivery/mj-h02-4/closure-150-about.jpg) · [Exit confirmation](../delivery/mj-h02-4/closure-150-exit.jpg) |
| DPI 200% | Effective 192 DPI on the primary display. Start and Stop completed with a managed strategy. Settings Save and Cancel and About Close remained accessible. Restore defaults confirmation displayed both choices. | PASS | [Running](../delivery/mj-h02-4/closure-200-running.jpg) · [Settings](../delivery/mj-h02-4/closure-200-settings.jpg) · [About](../delivery/mj-h02-4/closure-200-about.jpg) · [Restore defaults confirmation](../delivery/mj-h02-4/closure-200-restore-defaults.jpg) |
| Minimum window size | At minimum bounds, Start and the footer stayed visible. Settings and About scrolled to Privacy and View source code with their dialog actions still visible. | PASS | [MainForm](../delivery/mj-h02-4/diagnostic-minimum-main.jpg) · [Settings](../delivery/mj-h02-4/diagnostic-minimum-settings.jpg) · [About](../delivery/mj-h02-4/diagnostic-minimum-about.jpg) |
| High contrast | Windows Aquatic, confirmed by `SystemInformation.HighContrast=True`, took precedence over the explicit Dark preference. Stopped, Running with a managed strategy, locked fields, Settings, About and the restore confirmation used Windows colors. | PASS | [Stopped](../delivery/mj-h02-4/closure-hc-stopped.jpg) · [Running](../delivery/mj-h02-4/closure-hc-running.jpg) · [Settings](../delivery/mj-h02-4/closure-hc-settings.jpg) · [About](../delivery/mj-h02-4/closure-hc-about.jpg) · [Confirmation](../delivery/mj-h02-4/closure-hc-confirmation.jpg) |
| Notification icon selection | With the same Dark diagnostic window, Windows switched from dark to light shell. The probe observed the assigned 20 × 20 icon variants for Stopped and Keep Awake Running in both shell modes. | PASS | WinForms `NotifyIcon` inspection with a managed strategy. [Observed variants](../delivery/mj-h02-4/DELIVERY_REPORT.md#menú-e-iconos-de-la-bandeja) |
| System tray menu commands | The diagnostic opened MouJig's real context menu. Start and Stop succeeded with a managed strategy, About opened and closed during Running, and Exit closed the stopped process. | PASS | [Stopped menu](../delivery/mj-h02-4/closure-tray-stopped-menu.jpg) · [Running menu](../delivery/mj-h02-4/closure-tray-running-menu.jpg) · [About](../delivery/mj-h02-4/closure-tray-about-running.jpg) |
| Explorer notification area | Locate the icon, verify the Stopped tooltip and menu, start from the tray, verify the active icon and Stop, open About while Running, close About and stop from the tray, verify Stopped, and exit. | OWNER PASS (8/8) | [Direct owner confirmation and scenario list](../delivery/mj-h02-4/DELIVERY_REPORT.md#confirmación-directa-del-propietario) |
| Designer | Open MainForm in Visual Studio and inspect its design-time controls. | PASS | [Initial parser error](../delivery/mj-h02-4/closure-designer-before.jpg) · [Loaded design surface after correction](../delivery/mj-h02-4/closure-designer-loaded.jpg). The `/noscale` session exposed the mode selector, action panel, Start, Settings and About in the design tree. Runtime layout is covered by the visual DPI checks. |
| Native engines | Real cursor moves, system requests, global hotkey, startup and sign-in reliability. | NOT_EXECUTED | Prior native evidence and H03 follow-up are tracked in the [roadmap](../architecture/ROADMAP.md). |

## Calculated and managed checks

| Criterion | Result | Method |
| --- | --- | --- |
| Owned text, focus, glyph and action contrast | PASS | Relative luminance tests against the active palette. [Values and ratios](../design/DESIGN_TOKENS.md) |
| Contrast-theme precedence and stored appearances | PASS | Deterministic mapping and system color precedence tests. |
| State and command presentation | PASS | Existing session tests cover start, cancellation, stop, fault, unavailable engine slot and display state. |
| Locked configuration | PASS | Native editor gating, read-only value, selection restoration and theme changes in managed tests. |
| Asset integrity and graphics ownership | PASS | Baseline SHA-256, 11 unchanged ICO assets, loading both tray sets, independent icon ownership and distinct action glyphs. |
| Designer action-panel regression | PASS | A unit test verifies the docked panel is backed by a Designer field. Visual Studio verifies the deserialization and design tree. |

## Deferred to H02.5

| Review | Criterion | H02.4 result |
| --- | --- | --- |
| REV-26 | Use Windows Narrator to verify spoken state changes, errors, control names, locked values and modal focus, plus the absence of unsolicited elapsed-time announcements. | NOT_EXECUTED. Narrator was shut down before speech evidence was captured. |
| REV-27 | Inspect icon legibility directly against the light shell of Explorer in Stopped and Running. | NOT_EXECUTED. The existing probe verified the selected icon variants. |
