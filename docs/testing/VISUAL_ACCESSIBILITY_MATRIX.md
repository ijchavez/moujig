# MJ-H02.4 visual and accessibility acceptance

**Review status** R1.1 candidate for owner review.

PASS means the stated criterion was observed or verified by the listed method. FAIL means an observed discrepancy remains. BLOCKED means the available surface or authorization prevented verification. NOT_EXECUTED means the check was outside this run. Calculated checks apply to application-owned colors. The matrix does not claim standards conformance.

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
| DPI 150% and 200% | Visual checks require an effective DPI of 144 or 192. | BLOCKED | See the effective scales in the [delivery report](../delivery/mj-h02-4/DELIVERY_REPORT.md). |
| Minimum window size | At minimum bounds, Start and the footer stayed visible. Settings and About scrolled to Privacy and View source code with their dialog actions still visible. | PASS | [MainForm](../delivery/mj-h02-4/diagnostic-minimum-main.jpg) · [Settings](../delivery/mj-h02-4/diagnostic-minimum-settings.jpg) · [About](../delivery/mj-h02-4/diagnostic-minimum-about.jpg) |
| High contrast | Render the actual Windows contrast theme. | BLOCKED | Requires authorization to switch the Windows contrast theme. |
| System tray | Stopped and active state icons and About/Exit on light and dark shell backgrounds. | BLOCKED | The desktop controller did not expose the Windows taskbar or overflow as targetable windows. |
| Screen reader | Hear state changes, errors and modal focus in a reader, including quiet elapsed updates. | NOT_EXECUTED | The live accessibility tree was inspected separately. |
| Designer | Open MainForm with the Visual Studio WinForms Designer and verify the design surface. | BLOCKED | Visual Studio opened the solution. The desktop controller returned `foreground window did not report a process id` and did not capture the Designer on retry. The parameterless constructor was exercised by the managed suite. |
| Native engines | Real cursor moves, system requests, global hotkey, startup and sign-in reliability. | NOT_EXECUTED | Prior native evidence and H03 follow-up are tracked in the [roadmap](../architecture/ROADMAP.md). |

## Calculated and managed checks

| Criterion | Result | Method |
| --- | --- | --- |
| Owned text, focus, glyph and action contrast | PASS | Relative luminance tests against the active palette. [Values and ratios](../design/DESIGN_TOKENS.md) |
| Contrast-theme precedence and stored appearances | PASS | Deterministic mapping and system color precedence tests. |
| State and command presentation | PASS | Existing session tests cover start, cancellation, stop, fault, unavailable engine slot and display state. |
| Locked configuration | PASS | Native editor gating, read-only value, selection restoration and theme changes in managed tests. |
| Asset integrity and graphics ownership | PASS | Baseline SHA-256, 11 unchanged ICO assets, loading both tray sets, independent icon ownership and distinct action glyphs. |
