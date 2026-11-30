# Product requirements

These requirements describe planned product behavior. The [roadmap](ROADMAP.md) maps them to milestones. H00 acceptance concerns the development shell, repository setup, architecture checks, documentation, and CI configuration.

## Functional requirements

| ID | Requirement | Planned milestone |
| --- | --- | --- |
| RF-01 | Start and stop a session explicitly. Start the application in the stopped state. | MJ-H01, MJ-H02 |
| RF-02 | Configure the motion interval. | MJ-H01, MJ-H02 |
| RF-03 | Configure the cursor displacement. | MJ-H01, MJ-H02 |
| RF-04 | Minimize to the system tray with an explicit Exit action. | MJ-H02 |
| RF-05 | Avoid interfering with active use of the computer. | MJ-H01, MJ-H03 |
| RF-06 | Configure a maximum session duration. | MJ-H01, MJ-H02 |
| RF-07 | Use Keep Awake independently, with optional display retention. | MJ-H01, MJ-H02 |
| RF-08 | Persist preferences locally. | MJ-H02 |
| RF-09 | Configure a keyboard shortcut. | MJ-H02 |
| RF-10 | Offer optional Windows startup, disabled by default. Sessions still require explicit activation. | MJ-H02 |
| RF-11 | Show the current operating state. | MJ-H02 |
| RF-12 | Show elapsed session time. | MJ-H02 |
| RF-13 | Select light or dark appearance. | MJ-H02 |
| RF-14 | Release resources on stop or close, with no MouJig process remaining after Exit. | MJ-H01, MJ-H03 |
| RF-15 | Enforce a single instance with the intended Windows session scope. | MJ-H02, MJ-H03 |
| RF-16 | Restore normal system behavior on session end by releasing requests owned by MouJig. | MJ-H01, MJ-H03 |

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
