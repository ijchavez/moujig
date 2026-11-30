# Test strategy

## MJ-H00 verification

- The xUnit suite checks the four production project target frameworks, WinForms isolation, declared framework and package dependencies, allowed project references, and membership of all production projects and the test project in the solution.
- Run tests from a checkout. They read `.csproj` and `.slnx` files. Future build imports, dynamic project references, and changes to the MSBuild rules need separate review because the tests inspect XML declarations.
- GitHub Actions builds and tests on Windows. It retains a TRX when the test step ran and requires a successful TRX summary with consistent counters and at least one executed test. The workflow's presence is separate from remote execution evidence.
- For a local desktop smoke check, launch the Release shell on Windows. Verify that it opens, shows `MouJig 0.1.0` and the MJ-H00 development message, then use the standard Close action. Verify that the application process exits. H00 adds no UI automation framework or synthetic input tests.

## Quality engineering responsibilities

Developers own unit testing, architecture testing, and component integration testing. The product owner, acting as QA Automation Engineer, owns the design, architecture, and implementation of the E2E framework. Codex requires specific owner authorization to implement that framework.

The future framework will be open source, use C#, and live in a separate E2E test project. FlaUI and xUnit are candidates for a later proof of concept. Prioritize black-box tests against the built product executable. Developers should design for testability and give controls stable accessible names and keyboard-operable behavior.

Framework implementation is deferred until functional development is complete. Run graphical E2E tests locally on demand. Development CI excludes automatic graphical E2E execution. E2E uses existing developer or QA workstations without dedicated infrastructure or self-hosted runners. Automation dependencies stay in the test project and out of the distributed product. H00.1 records this decision as documentation only.

## MJ-H01.1 verification

- The existing architecture tests still verify project and WinForms boundaries. The managed session suite tests Core configuration and Application lifecycle through strategy doubles. No native calls, desktop fixtures, or E2E automation run in development CI.
- The session tests cover start and stop races, expiration, cleanup after partial startup, work and cleanup failures, safe restart, and the absence of work after stop. `FakeTimeProvider` drives virtual time. Completion signals control interleavings, and timeouts serve only as deadlock guards.
- See the [session lifecycle contract](../architecture/SESSION_LIFECYCLE.md) for the documented transition and recovery semantics.

## MJ-H01.2 verification

- The existing 30 cases remain in the suite, including the five original architecture cases. The test project targets Windows to reference the Windows adapter. It does not require WinForms or additional packages.
- Power operation doubles verify system and optional display requests, startup failures, partial acquisition, cancellation, release order, close attempts, and cleanup errors. The tests exercise the managed `SafeHandle` release path with an injected close function.
- Component tests compose Keep Awake with `SessionEngine`. They cover Stop during acquisition, virtual-time expiration, repeated sessions, throwing cancellation callbacks, and the engine's response to a close error. Reflection checks the adapter's actual P/Invoke entry points and verifies that the inner assemblies contain none. A layout test validates the managed size and offsets of `REASON_CONTEXT`.
- The automated suite makes no real power requests. Native marshalling at the Windows boundary, power policy effects, standard-user behavior, and Windows shutdown still need controlled validation.

## MJ-H01.3 verification

- Preserve the 49 H01.2 cases. Mouse Jiggler component tests use operation doubles and a clock backed by `FakeTimeProvider`. They cover delayed work, cancellation before and during an operation, expiration, restart, independence from Keep Awake, activity checks, desktop changes, monitor and clipping bounds, and short or invalid insertion counts.
- The production packet builder is tested without invoking Windows. Tests check the `INPUT` union size and offsets and verify that relative motion is the sole flag, with no wheel, mouse button, or keyboard event. Reflection verifies the original four Keep Awake imports, the dedicated mouse allowlist, and the absence of additional imports in the Windows adapter or the inner assemblies.
- Automatic CI issues no power requests and inserts no input. The suite verifies managed behavior and interop structure. Pointer transformations, standard-user desktop queries, security boundaries, and power policy behavior require controlled checks.

## Owner-approved Windows check

Run each scenario only with explicit owner authorization, before functional Desktop integration. Use a dedicated interactive Windows 11 x64 test environment and sign in at the physical console as a standard user. Save work before testing lock, session switches, Sleep, or shutdown. Record the tested commit, Windows build, device, power source, monitor layout, DPI scales, pointer settings, and observed results.

1. From the checkout root, prepare a temporary console host in the ignored `artifacts/` directory.

   ```powershell
   dotnet new console --output artifacts/native-engine-check --framework net10.0 --no-restore
   $checkProject = 'artifacts/native-engine-check/native-engine-check.csproj'
   (Get-Content -LiteralPath $checkProject -Raw).Replace(
       '<TargetFramework>net10.0</TargetFramework>', '<TargetFramework>net10.0-windows</TargetFramework>') |
       Set-Content -LiteralPath $checkProject
   dotnet add $checkProject reference src/MouJig.Infrastructure.Windows/MouJig.Infrastructure.Windows.csproj
   ```

2. Replace the host's `Program.cs` with the following code. Building the host has no native side effects. Running it starts one explicitly selected native session.

   ```csharp
   using MouJig.Application;
   using MouJig.Core;
   using MouJig.Infrastructure.Windows;

   SessionMode mode = args switch
   {
       ["mouse"] => SessionMode.MouseJiggler,
       ["power"] or ["power", "--display"] => SessionMode.KeepAwake,
       _ => throw new ArgumentException("Choose mouse, power, or power --display.")
   };
   var duration = TimeSpan.FromMinutes(2);
   var engine = new SessionEngine(new Dictionary<SessionMode, ISessionStrategy>
   {
       [SessionMode.KeepAwake] = new KeepAwakeStrategy(new KeepAwakeOptions(args.Contains("--display"))),
       [SessionMode.MouseJiggler] = new MouseJigglerStrategy(new MouseJigglerOptions())
   });

   var interrupt = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
   Console.CancelKeyPress += (_, signal) =>
   {
       signal.Cancel = true;
       interrupt.TrySetResult();
   };

   try
   {
       if (!await engine.StartAsync(new SessionOptions(mode, duration)))
       {
           throw new InvalidOperationException("The session did not start.");
       }

       Console.WriteLine($"{mode} active for at most {duration.TotalSeconds} seconds. Press Ctrl+C to stop early.");
       if (await Task.WhenAny(Task.Delay(duration + TimeSpan.FromSeconds(2)), interrupt.Task) != interrupt.Task
           && engine.Snapshot.State != SessionState.Stopped)
       {
           throw new InvalidOperationException("The session did not stop successfully at its deadline.");
       }
   }
   finally
   {
       await engine.StopAsync();
       Console.WriteLine(engine.Snapshot);
   }
   ```

3. Run `dotnet build $checkProject -c Release` from the checkout. Use `dotnet run --project $checkProject -c Release --no-build -- mouse` for Mouse Jiggler. Use `-- power` and `-- power --display` for the two Keep Awake runs. Test one mode at a time. Compare observations before, during, and after each run. Stop one run of each mode with Ctrl+C and let another reach its deadline. Confirm the host exits and record its final snapshot and any faults.

### Keep Awake scenarios

1. Record `powercfg /a` and `powercfg /requests` at baseline. Use a separate diagnostic console if inspecting requests requires elevation. Keep the test host under the standard account.
2. During each run, verify the test process and the `MouJig Keep Awake session` reason under `SYSTEM`. Verify `DISPLAY` exists for the run with `--display`. After each run, check that the test process's entries disappear. Confirm that a Keep Awake session produces no cursor motion.
3. Observe idle timeout with settings and a finite test duration that allow the comparison. Exercise explicit Sleep, console lock, and shutdown in separate runs. Compare AC and Modern Standby on battery where available. Record whether explicit Sleep removes the requests and separate Windows power policy from what the strategy requests. Leave Windows power policies and other applications' requests untouched. [Powercfg diagnostics](https://learn.microsoft.com/en-us/windows-hardware/design/device-experiences/powercfg-command-line-options#requests) · [Windows power limitations](../adr/ADR-004-native-windows-integration.md#windows-limits)

### Mouse Jiggler scenarios

1. Focus a harmless test window, release mouse buttons, and place the pointer well inside a monitor. Observe the first attempt after the default 30-second delay. Observe subsequent eligible attempts and record direction and actual screen displacement using a passive observation method such as a camera or a capture that includes the cursor. Compare observations with the 2-pixel nominal request and check for cursor motion only. Compare `powercfg /requests` with baseline.
2. Repeat with ordinary movement or typing near an interval, then with mouse capture or a drag in the test window. Confirm that these interactions suppress the attempt when detected. Observe the next eligible idle interval and note any interaction the heuristic misses.
3. Test the left and right edges and monitor gaps, including a secondary monitor left of or above the primary, mixed scaling, and a display topology change between attempts. Compare pointer acceleration enabled and disabled where feasible and record the settings. Note skips, drift, clipping, and boundary anomalies. Restore the test environment's original settings.
4. In separate runs, span an interval during console lock, a user switch, or a disconnected or remote session. On the test machine, observe Windows handling of an elevated foreground or a secure consent desktop while the host remains standard user. Record visible motion and any insertion fault. An interval without visible motion can also be an accepted event with no measurable displacement. Leave protected desktops and permissions under Windows control.
5. Keep the test window visible and observe for at least one further interval after Stop and expiration. Record any motion and the final position. Stop submits no restoration. If motion coincides with Stop, record its timing because Windows may deliver a previously accepted event after the stop signal.

Keep these runs outside automated CI. The [API decision](../adr/ADR-004-native-windows-integration.md#mouse-jiggler-decision) describes the desktop and activity probes.

## Future coverage

| Test type | Scenarios and evidence | When |
| --- | --- | --- |
| Architecture | Expand dependency checks for evaluated imports if introduced. Keep WinForms and native entry points outside the inner modules. Review direct and transitive production dependencies. | MJ-H01 onward |
| Integration | Repeat controlled native scenarios with the functional desktop application and broaden Windows configuration coverage. Verify native failure reporting, request acquisition and release, and user sleep, lock and shutdown behavior. | MJ-H03 |
| UI | Check the default stopped state, start and stop, elapsed time, tray, explicit Exit, keyboard navigation, screen readers, scaling and mixed DPI. Select an automation tool only after controls and acceptance flows stabilize. | MJ-H02, MJ-H03 |
| Reliability | Run repeated and concurrent transitions, stop during waiting or an operation in flight, inject failures before and after resource acquisition, and verify cleanup on Exit. Run 8- and 24-hour soak sessions. | MJ-H03 |
| Performance | Measure CPU and memory for stopped state and each mode on a recorded machine. Report CPU normalization, interval, desktop setup, working set and private bytes, and resource counts. Evaluate the 1% CPU and aspirational 50 MB RAM targets using the observed data. | MJ-H03 |
| Exploratory | Exercise monitor changes, negative origins, DPI scaling, different power configurations, rapid interaction, permission failures and interrupted shutdown. Capture Windows, hardware and build versions. | MJ-H03 |
| Security | Confirm standard-user execution, scope of native calls, offline behavior, absent runtime data collection, no unexpected input, package integrity and resource cleanup. Use isolated Windows test sessions for tests that intentionally exercise native behavior. | MJ-H03, MJ-H04 |

Use fakes to test stop, concurrent start, scheduling and exception paths before exercising the Windows adapters. Check that stopping cancels and drains owned work, that power requests are cleared through the correct ownership mechanism, and that failures do not leave a session active indefinitely. Record native release and cleanup observations separately from managed assertions.
