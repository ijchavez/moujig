# Product vision

MouJig is a lightweight, open-source mouse jiggler and keep-awake utility for Windows. The repository is named `moujig`, the root namespace is `MouJig`, and the solution is `MouJig.slnx`. The intended executable is `MouJig.exe`. Development starts at 0.1.0 and the first stable release target is 1.0.0. The proposed tagline is “Move less. Stay awake.” These decisions come from MJ-H00 Addendum A01.

## Planned modes

- **Mouse Jiggler** moves the pointer a small, user-configured amount during a deliberately started session. It must minimize interference with active interaction. Scope is limited to cursor motion, with no clicks or keyboard events.
- **Keep Awake** uses Windows power management to request temporary prevention of automatic sleep. Keeping the display on is a separate option. The mode works independently of cursor movement. Explicit sleep, lock, and shutdown actions remain available.

Users can inspect the source and build it themselves. Distribution is intended to be free, portable, and MIT-licensed. Execution must work offline without administrative privileges, services, drivers, telemetry, accounts, ads, personal data collection, a backend, a database, or a runtime cloud dependency. The application starts stopped and exits fully on explicit Exit. It must respect OS security boundaries and applicable device policies. There is no guarantee of any third-party presence or monitoring behavior.

MJ-H00 delivers a development shell and engineering foundation. The engines, session controls, and packaging belong to later milestones. See the [requirements](REQUIREMENTS.md) and [roadmap](ROADMAP.md).
