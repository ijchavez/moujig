# Test strategy

## MJ-H00 verification

- The xUnit suite checks the four production project target frameworks, WinForms isolation, declared framework and package dependencies, allowed project references, and membership of all production projects and the test project in the solution.
- Run tests from a checkout. They read `.csproj` and `.slnx` files. Future build imports, dynamic project references, and changes to the MSBuild rules need separate review because the tests inspect XML declarations.
- GitHub Actions builds and tests on Windows. It retains a TRX when the test step ran and requires a successful TRX summary with consistent counters and at least one executed test. The workflow's presence is separate from remote execution evidence.
- For a local desktop smoke check, launch the Release shell on Windows. Verify that it opens, shows `MouJig 0.1.0` and the MJ-H00 development message, then use the standard Close action. Verify that the application process exits. H00 adds no UI automation framework or synthetic input tests.

## Quality engineering responsibilities

Developers own unit testing, architecture testing, and component integration testing. The product owner, acting as QA Automation Engineer, owns the design, architecture, and implementation of the E2E framework. Codex requires specific owner authorization to implement that framework.

The future framework will be open source, use C#, and live in a separate E2E test project. FlaUI and xUnit are candidates for a later proof of concept. Prioritize black-box tests against the built product executable. Developers should design for testability and give controls stable accessible names and keyboard-operable behavior.

Run graphical E2E tests locally on demand. Development CI excludes automatic graphical E2E execution. E2E uses existing developer or QA workstations without dedicated infrastructure or self-hosted runners. Automation dependencies stay in the test project and out of the distributed product. H00.1 records this decision as documentation only.

## MJ-H01.1 verification

- The existing architecture tests still verify project and WinForms boundaries. The managed session suite tests Core configuration and Application lifecycle through strategy doubles. No native calls, desktop fixtures, or E2E automation run in development CI.
- The session tests cover start and stop races, expiration, cleanup after partial startup, work and cleanup failures, safe restart, and the absence of work after stop. `FakeTimeProvider` drives virtual time. Completion signals control interleavings, and timeouts serve only as deadlock guards.
- See the [session lifecycle contract](../architecture/SESSION_LIFECYCLE.md) for the documented transition and recovery semantics.

## Future coverage

| Test type | Scenarios and evidence | When |
| --- | --- | --- |
| Unit | Start and stop transitions, repeat commands, invalid settings, deadlines, cancellation before and during work, interleavings, timer ticks and exceptions. Use fakes for time and OS operations. Verify that Keep Awake makes zero cursor calls. | MJ-H01 |
| Architecture | Expand dependency checks for evaluated imports if introduced. Keep WinForms and native entry points outside the inner modules. Review direct and transitive production dependencies. | MJ-H01 onward |
| Integration | Validate shared cursor position, monitor coordinates and edges, session changes, native failure reporting, request acquisition and release, and user sleep, lock and shutdown behavior. Start on Windows 11 x64 under a standard account. | MJ-H03 |
| UI | Check the default stopped state, start and stop, elapsed time, tray, explicit Exit, keyboard navigation, screen readers, scaling and mixed DPI. Select an automation tool only after controls and acceptance flows stabilize. | MJ-H02, MJ-H03 |
| Reliability | Run repeated and concurrent transitions, stop during waiting or an operation in flight, inject failures before and after resource acquisition, and verify cleanup on Exit. Run 8- and 24-hour soak sessions. | MJ-H03 |
| Performance | Measure CPU and memory for stopped state and each mode on a recorded machine. Report CPU normalization, interval, desktop setup, working set and private bytes, and resource counts. Evaluate the 1% CPU and aspirational 50 MB RAM targets using the observed data. | MJ-H03 |
| Exploratory | Exercise monitor changes, negative origins, DPI scaling, different power configurations, rapid interaction, permission failures and interrupted shutdown. Capture Windows, hardware and build versions. | MJ-H03 |
| Security | Confirm standard-user execution, scope of native calls, offline behavior, absent runtime data collection, no unexpected input, package integrity and resource cleanup. Use isolated Windows test sessions for tests that intentionally exercise native behavior. | MJ-H03, MJ-H04 |

Use fakes to test stop, concurrent start, scheduling and exception paths before exercising the Windows adapters. Check that stopping cancels and drains owned work, that power requests are cleared through the correct ownership mechanism, and that failures do not leave a session active indefinitely. Record native release and cleanup observations separately from managed assertions.
