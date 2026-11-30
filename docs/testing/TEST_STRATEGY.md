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

## MJ-H01.2 verification

- The existing 30 cases remain in the suite, including the five original architecture cases. The test project targets Windows to reference the Windows adapter. It does not require WinForms or additional packages.
- Power operation doubles verify system and optional display requests, startup failures, partial acquisition, cancellation, release order, close attempts, and cleanup errors. The tests exercise the managed `SafeHandle` release path with an injected close function.
- Component tests compose Keep Awake with `SessionEngine`. They cover Stop during acquisition, virtual-time expiration, repeated sessions, throwing cancellation callbacks, and the engine's response to a close error. Reflection checks the adapter's actual P/Invoke entry points and verifies that the inner assemblies contain none. A layout test validates the managed size and offsets of `REASON_CONTEXT`.
- The automated suite makes no real power requests. Native marshalling at the Windows boundary, power policy effects, standard-user behavior, and Windows shutdown still need controlled validation.

### Owner-approved Windows check

1. Use a Windows 11 x64 test machine with a standard-user session, record the OS build and power source, and inspect existing settings with `powercfg /a` and `powercfg /requests`. Use a separate diagnostic console if inspecting requests requires elevation. Keep the test program under the standard account.
2. From the checkout root, create a temporary `net10.0-windows` console project under the ignored `artifacts/` directory. Reference `src/MouJig.Infrastructure.Windows/MouJig.Infrastructure.Windows.csproj` and use the following `Program.cs`. This program issues real requests when run.

   ```csharp
   using MouJig.Application;
   using MouJig.Core;
   using MouJig.Infrastructure.Windows;

   var interrupt = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
   Console.CancelKeyPress += (_, signal) =>
   {
       signal.Cancel = true;
       interrupt.TrySetResult();
   };

   var duration = TimeSpan.FromMinutes(2);
   var strategy = new KeepAwakeStrategy(new KeepAwakeOptions(args.Contains("--display")));
   var engine = new SessionEngine(new Dictionary<SessionMode, ISessionStrategy>
   {
       [SessionMode.KeepAwake] = strategy
   });

   try
   {
       if (!await engine.StartAsync(new SessionOptions(SessionMode.KeepAwake, duration)))
       {
           throw new InvalidOperationException("Keep Awake did not start.");
       }

       Console.WriteLine("Keep Awake active. Press Ctrl+C to stop early.");
       await Task.WhenAny(Task.Delay(duration), interrupt.Task);
   }
   finally
   {
       await engine.StopAsync();
       Console.WriteLine(engine.Snapshot);
   }
   ```

3. Run the temporary project once without arguments and once with `-- --display`. While each session is active, use `powercfg /requests` to check the test process and the `MouJig Keep Awake session` reason under `SYSTEM`, and under `DISPLAY` only for the second run. Stop one run with Ctrl+C and let the other reach its deadline. Compare requests before, during, and after each run. Confirm that the test process exits and its entries disappear. Record any native errors or policy overrides.
4. Also observe idle timeout with settings and a session duration that allow the comparison. Exercise explicit Sleep, console lock, and shutdown separately after saving work. Use Modern Standby on battery and AC where available. Record observed behavior and release separately for each configuration. Maintain a finite session duration and leave Windows power policies and other applications' requests untouched.

Run these checks only with explicit owner authorization, outside automated CI. [Powercfg diagnostics](https://learn.microsoft.com/en-us/windows-hardware/design/device-experiences/powercfg-command-line-options#requests) · [Windows power limitations](../adr/ADR-004-native-windows-integration.md#windows-limits)

## Future coverage

| Test type | Scenarios and evidence | When |
| --- | --- | --- |
| Unit | Extend session and cancellation tests to native cursor operations using doubles. Verify timing, interleavings, and error handling. | After MJ-H01.2 |
| Architecture | Expand dependency checks for evaluated imports if introduced. Keep WinForms and native entry points outside the inner modules. Review direct and transitive production dependencies. | MJ-H01 onward |
| Integration | Validate shared cursor position, monitor coordinates and edges, session changes, native failure reporting, request acquisition and release, and user sleep, lock and shutdown behavior. Start on Windows 11 x64 under a standard account. | MJ-H03 |
| UI | Check the default stopped state, start and stop, elapsed time, tray, explicit Exit, keyboard navigation, screen readers, scaling and mixed DPI. Select an automation tool only after controls and acceptance flows stabilize. | MJ-H02, MJ-H03 |
| Reliability | Run repeated and concurrent transitions, stop during waiting or an operation in flight, inject failures before and after resource acquisition, and verify cleanup on Exit. Run 8- and 24-hour soak sessions. | MJ-H03 |
| Performance | Measure CPU and memory for stopped state and each mode on a recorded machine. Report CPU normalization, interval, desktop setup, working set and private bytes, and resource counts. Evaluate the 1% CPU and aspirational 50 MB RAM targets using the observed data. | MJ-H03 |
| Exploratory | Exercise monitor changes, negative origins, DPI scaling, different power configurations, rapid interaction, permission failures and interrupted shutdown. Capture Windows, hardware and build versions. | MJ-H03 |
| Security | Confirm standard-user execution, scope of native calls, offline behavior, absent runtime data collection, no unexpected input, package integrity and resource cleanup. Use isolated Windows test sessions for tests that intentionally exercise native behavior. | MJ-H03, MJ-H04 |

Use fakes to test stop, concurrent start, scheduling and exception paths before exercising the Windows adapters. Check that stopping cancels and drains owned work, that power requests are cleared through the correct ownership mechanism, and that failures do not leave a session active indefinitely. Record native release and cleanup observations separately from managed assertions.
