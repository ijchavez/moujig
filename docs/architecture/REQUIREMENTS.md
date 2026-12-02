# Product requirements

The [roadmap](ROADMAP.md) maps product requirements to milestones. MJ-H01 implements and validates the two Windows engines. MJ-H02.1 connects the functional desktop shell to the managed lifecycle. See the [session lifecycle](SESSION_LIFECYCLE.md) and [R1 UX contract](../design/DESKTOP_UX_CONTRACT.md).

## Functional requirements

| ID | Requirement | Planned milestone |
| --- | --- | --- |
| RF-01 | Start and stop a session explicitly. Start the application in the stopped state. | MJ-H01, MJ-H02 |
| RF-02 | Configure the motion interval. | MJ-H01, MJ-H02 |
| RF-03 | Configure the cursor displacement. | MJ-H01, MJ-H02 |
| RF-04 | Minimize to the system tray by default, with standard taskbar minimize available as a preference. Keep an explicit Exit action. | MJ-H02.2, MJ-H02.3 |
| RF-05 | Avoid interfering with active use of the computer. | MJ-H01, MJ-H03 |
| RF-06 | Configure a maximum session duration. | MJ-H01, MJ-H02 |
| RF-07 | Use Keep Awake independently, with optional display retention. | MJ-H01.2, MJ-H02 |
| RF-08 | Persist validated general and operational preferences locally, with explicit recovery and defaults restoration. | MJ-H02.3 |
| RF-09 | Offer an opt-in configurable global Start/Stop shortcut. | MJ-H02.3 |
| RF-10 | Offer optional Windows startup, disabled by default. Sessions still require explicit activation. | MJ-H02.3 |
| RF-11 | Show the current operating state. | MJ-H02 |
| RF-12 | Show elapsed session time. | MJ-H02 |
| RF-13 | Select Follow Windows, Light or Dark. Apply the choice at next launch in MJ-H02.3. | MJ-H02.3, MJ-H02.4 |
| RF-14 | Release resources on stop or close, with no MouJig process remaining after Exit. | MJ-H01, MJ-H02.1, MJ-H02.2, MJ-H03 |
| RF-15 | Enforce a single instance with the intended Windows session scope. | MJ-H02.2, MJ-H03 |
| RF-16 | Restore normal system behavior on session end by releasing requests owned by MouJig. | MJ-H01, MJ-H03 |

## Managed evidence in MJ-H01.1

| Requirements | Evidence |
| --- | --- |
| RF-01, RF-06 | Explicit start and stop, one active session, monotonic elapsed time, and optional automatic expiration. |
| RF-14, RF-16 | Cancellation drains strategy work before cleanup completes. Engine tests verify release through test doubles. Native restoration and process Exit require later evidence. |
| RNF-05, RNF-06 | The engine awaits work and cleanup without blocking waits or overlapping sessions. UI responsiveness and native resource counts remain pending. |
| RNF-08, RNF-09 | Immutable options validate mode and duration. Startup, work, and cleanup failures are observable, with restart allowed only after successful release. |

## Keep Awake component evidence in MJ-H01.2

| Requirements | Evidence |
| --- | --- |
| RF-05, RF-07 | The strategy always requests idle sleep prevention and optionally requests display retention. Tests verify which operations it calls. The Windows adapter imports only power request and handle APIs. |
| RF-06, RF-14, RF-16 | Stop and expiration drain work before clearing acquired counts and closing the owned handle. Doubles verify partial acquisition and repeated sessions. Windows power behavior and desktop Exit still require validation. |
| RNF-05, RNF-06, RNF-08, RNF-09 | Start and Stop queue synchronous interop. Configuration is immutable and the boolean display option keeps system prevention mandatory. Tests cover configuration rejection, cancellation, and release diagnostics. |
| RNF-14, RNF-15 | The binding calls desktop Windows APIs with no elevation mechanism and uses the .NET runtime without new packages. A controlled standard-user run remains pending. |

## Mouse Jiggler component evidence in MJ-H01.3

| Requirements | Evidence |
| --- | --- |
| RF-01, RF-06, RF-14, RF-16 | Tests start explicitly, cancel pending waits, drain an in-flight call and reach the engine deadline. A successful Stop leaves no further adapter calls. Mouse Jiggler holds no power request or cursor position to restore. Desktop Exit and native event delivery await controlled checks. |
| RF-02, RF-03, RNF-08 | Immutable options validate the interval and nominal displacement. Defaults are 30 seconds and 2 pixels. Tests verify the inclusive bounds and the interval using virtual time. |
| RF-05, RNF-10, RNF-11 | Probes for activity, desktop, and movement bounds can suppress a tick. Doubles cover activity changes, negative coordinates, monitor boundaries, and cursor confinement. Hardware validation still covers real displacement, races and mixed-DPI behavior. |
| RNF-05, RNF-06, RNF-09 | The strategy waits asynchronously and runs a single synchronous attempt on a worker at a time. Unknown safety data suppresses an attempt. Insertion count errors fault the session and are visible in its snapshot. |
| RNF-07, RNF-14, RNF-15 | Approved imports are checked structurally. The component runs offline with no new packages or elevation mechanism. Standard-user behavior still requires a controlled run. |

## Native evidence in MJ-H01.4

All 16 essential cases passed on the documented native validation host. H03 retains KA-09 and KA-10 for power policy and disruptive actions, and MJ-06 and MJ-07 for display geometry and pointer settings. [Native validation matrix](../testing/NATIVE_VALIDATION_MATRIX.md)

## Desktop evidence in MJ-H02.1

| Requirements | Evidence |
| --- | --- |
| RF-01, RF-02, RF-03, RF-06, RF-07 | Stopped at launch, explicit activation, editable options before admission, and separate mode configuration. The indefinite duration maps to `null`. |
| RF-11, RF-12, RNF-09 | Engine state, elapsed time, and friendly errors with diagnostic details. The engine determines whether a fault permits restart. |
| RF-14, RF-16, RNF-04, RNF-05, RNF-06 | The UI awaits cancellation and cleanup. Tests coordinate close and resource failure using doubles. The stopped-state smoke verifies process exit. Active native sessions through the UI need separate authorization and evidence. |
| RNF-08, RNF-12, RNF-15 | Immutable, validated options, keyboard-operable controls with accessible names, and zero production NuGet dependencies. Broader DPI, screen reader and contrast-theme validation are tracked in later milestones. |

## Tray evidence in MJ-H02.2

MJ-H02.2 addresses RF-04 and RF-15 with notification-area minimize and restore, shared Exit, and admission by Windows account and session. For RF-14 and RF-16, the tray reuses the close contract and waits for release before process exit. Managed tests exercise admission, IPC, and bounded cancellation. Read the [delivery evidence](../delivery/mj-h02-2/DELIVERY_REPORT.md) for the scope of the interactive smoke.

## Settings evidence in MJ-H02.3

Managed tests for RF-04 and RF-08 through RF-10 cover minimize behavior, schema validation and recovery, cross-session write conflicts, and startup and hotkey lifecycle through doubles. RF-01 still applies at every launch. RF-13 uses the saved appearance at startup. The [delivery evidence](../delivery/mj-h02-3/DELIVERY_REPORT.md) records the interactive checks and Windows validation still pending.

## Non-functional requirements

| ID | Objective | Future evidence |
| --- | --- | --- |
| RNF-01 | CPU use below 1% in normal conditions, subject to measurement. | Compare stopped and active baselines and specify the metric and normalization. |
| RNF-02 | RAM below 50 MB as an aspirational goal. | Record working set and private bytes by mode and distribution type. |
| RNF-03 | Run reliably for 8 and 24 hours. | Soak tests with periodic samples and resource counts. |
| RNF-04 | Keep the interface responsive. | Exercise transitions and controls while sessions run. |
| RNF-05 | Keep the UI thread free of blocking work. | Inspect code and responsiveness under delays and cancellation. |
| RNF-06 | Avoid resource leaks. | Track process, handle and memory behavior across repeated sessions and Exit. |
| RNF-07 | Run without a network connection. | Exercise a release candidate offline and inspect for network attempts. |
| RNF-08 | Validate configuration. | Exercise boundaries, invalid values, and unreadable local settings. |
| RNF-09 | Handle errors explicitly. | Exercise expected native, persistence and lifecycle failures. |
| RNF-10 | Support multiple monitors. | Test screen bounds, edges, negative coordinates, and monitor changes. |
| RNF-11 | Support various DPI scales. | Exercise mixed DPI, scaling, and moving the window between displays. |
| RNF-12 | Provide accessible keyboard navigation. | Verify tab order, focus, shortcuts and screen-reader announcements. |
| RNF-13 | Ship a portable Windows x64 distribution. | Test the built artifact on Windows without prerequisite setup. |
| RNF-14 | Work under standard user privileges. | Run the scope of each mode in a standard-user session. |
| RNF-15 | Keep dependencies auditable. | Review the production graph, test packages, CI pins and release contents. |
