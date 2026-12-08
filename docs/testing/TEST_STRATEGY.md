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

MJ-H01.4 recorded six authorized runs and passed all 16 essential cases before Desktop integration. Four additional cases remain in H03. Use this procedure only with explicit owner authorization for the applicable scenarios. Use a dedicated interactive Windows 11 x64 test environment and sign in at the physical console as a standard user. Keep an innocuous test window in the foreground during mouse checks. Save work and obtain separate authorization for each disruptive scenario, including lock, session switches, Sleep, and shutdown. Record the tested commit, Windows build, device, power source, monitor layout, DPI scales, pointer settings, and observed results in the [native validation matrix](NATIVE_VALIDATION_MATRIX.md).

1. From the checkout root, prepare a temporary console host in the ignored `artifacts/` directory.

   ```powershell
   dotnet new console --name MouJig.NativeEngineCheck --output artifacts/mj-h01-4/native-engine-check --framework net10.0 --no-restore
   $checkProject = 'artifacts/mj-h01-4/native-engine-check/MouJig.NativeEngineCheck.csproj'
   (Get-Content -LiteralPath $checkProject -Raw).Replace(
       '<TargetFramework>net10.0</TargetFramework>', '<TargetFramework>net10.0-windows</TargetFramework>') |
       Set-Content -LiteralPath $checkProject
   dotnet add $checkProject reference src/MouJig.Infrastructure.Windows/MouJig.Infrastructure.Windows.csproj
   ```

2. Replace the host's `Program.cs` with the following code. Build and `--help` are safe preparation steps. A mode argument starts a native session.

   ```csharp
   using MouJig.Application;
   using MouJig.Core;
   using MouJig.Infrastructure.Windows;

   (SessionMode? Mode, bool KeepDisplayOn, int Runs) selection = args switch
   {
       ["power"] => (SessionMode.KeepAwake, false, 1),
       ["power", "--display"] => (SessionMode.KeepAwake, true, 1),
       ["power", "--twice"] => (SessionMode.KeepAwake, false, 2),
       ["mouse"] => (SessionMode.MouseJiggler, false, 1),
       _ => (null, false, 0)
   };

   if (selection.Mode is not { } mode)
   {
       Console.WriteLine("Usage: MouJig.NativeEngineCheck.exe power | power --display | power --twice | mouse");
       return args is ["--help"] ? 0 : 2;
   }

   var duration = TimeSpan.FromMinutes(2);
   var mouseOptions = new MouseJigglerOptions();
   ISessionStrategy strategy = mode == SessionMode.KeepAwake
       ? new KeepAwakeStrategy(new KeepAwakeOptions(selection.KeepDisplayOn))
       : new MouseJigglerStrategy(mouseOptions);
   var engine = new SessionEngine(new Dictionary<SessionMode, ISessionStrategy>
   {
       [mode] = strategy
   });

   var interrupt = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
   ConsoleCancelEventHandler cancel = (_, signal) =>
   {
       signal.Cancel = true;
       interrupt.TrySetResult();
   };
   Console.CancelKeyPress += cancel;

   try
   {
       Console.WriteLine($"{mode} (PID {Environment.ProcessId}), planned sessions: {selection.Runs}.");
       Console.WriteLine(mode == SessionMode.KeepAwake
           ? $"Display retention: {selection.KeepDisplayOn}."
           : $"Interval: {mouseOptions.Interval}. Nominal displacement: {mouseOptions.DisplacementPixels} px.");
       Console.WriteLine($"Maximum running time per session: {duration}. Press Ctrl+C in this console to stop.");

       for (int run = 1; run <= selection.Runs; run++)
       {
           if (interrupt.Task.IsCompleted)
           {
               Console.Error.WriteLine("Cancelled before all planned sessions started.");
               return 1;
           }

           Console.WriteLine($"{DateTimeOffset.Now:O} Starting session {run} of {selection.Runs}.");
           int result = await RunSessionAsync(engine, new SessionOptions(mode, duration), interrupt.Task);

           if (mode == SessionMode.KeepAwake)
           {
               Console.WriteLine("The host remains open for 15 seconds for post-stop power diagnostics.");
               await Task.Delay(TimeSpan.FromSeconds(15));
           }

           if (result != 0)
           {
               return result;
           }
       }

       return 0;
   }
   finally
   {
       Console.CancelKeyPress -= cancel;
   }

   static async Task<int> RunSessionAsync(SessionEngine engine, SessionOptions options, Task interrupt)
   {
       bool started = false;
       bool requestedStop = false;
       Exception? runError = null;
       Exception? stopError = null;

       try
       {
           Task<bool> startup = engine.StartAsync(options);
           if (await Task.WhenAny(startup, interrupt) == startup)
           {
               started = await startup;
           }

           if (started)
           {
               Console.WriteLine($"{DateTimeOffset.Now:O} Session started.");
               while (engine.Snapshot.State == SessionState.Running)
               {
                   if (await Task.WhenAny(Task.Delay(100), interrupt) == interrupt)
                   {
                       requestedStop = engine.Snapshot.State == SessionState.Running;
                       break;
                   }
               }
           }
       }
       catch (Exception error)
       {
           runError = error;
       }
       finally
       {
           try
           {
               await engine.StopAsync();
           }
           catch (Exception error)
           {
               stopError = error;
           }
       }

       SessionSnapshot final = engine.Snapshot;
       Console.WriteLine($"{DateTimeOffset.Now:O} Final snapshot: {final}");
       if (runError is not null && runError != final.Failure)
       {
           Console.Error.WriteLine($"Start or observation failed: {runError}");
       }
       if (stopError is not null)
       {
           Console.Error.WriteLine($"Cleanup failed: {stopError}");
       }
       if (final.Failure is not null)
       {
           Console.Error.WriteLine($"Session failed: {final.Failure}");
       }
       if (!started)
       {
           Console.Error.WriteLine(interrupt.IsCompleted
               ? "Stopped before startup was confirmed."
               : "Startup did not complete.");
       }

       bool expired = final.Elapsed >= options.MaximumDuration;
       if (runError is not null || stopError is not null || !started
           || final.State != SessionState.Stopped || final.Failure is not null)
       {
           return 1;
       }
       if (!expired && !requestedStop)
       {
           Console.Error.WriteLine("Session ended before the deadline without an explicit stop.");
           return 1;
       }

       Console.WriteLine(expired ? "Session expired and cleanup completed." : "Session stopped by Ctrl+C and cleanup completed.");
       return 0;
   }
   ```

3. Build from the checkout root. If `dotnet` is absent from `PATH`, use the installed x64 CLI as described in the [README](../../README.md#build-and-test).

   ```powershell
   dotnet build $checkProject --configuration Release --artifacts-path artifacts/mj-h01-4/host-build '-p:PlatformTarget=x64'
   & '.\artifacts\mj-h01-4\host-build\bin\MouJig.NativeEngineCheck\release\MouJig.NativeEngineCheck.exe' --help
   ```

4. After authorization, run one mode at a time from the checkout root. Start in a console that can receive Ctrl+C. For mouse runs, return focus to the innocuous test window early enough for the pointer to be idle at the first interval. Return focus to the console and press Ctrl+C for the explicit stop check. Wait for the final snapshot and process exit. Let a separate run reach the engine deadline. The 120-second maximum applies while Running. Startup and cleanup are outside that interval, and the host waits for cleanup to finish.

   | Mode | Exact command | Expected effect during the run |
   | --- | --- | --- |
   | Keep Awake | `& '.\artifacts\mj-h01-4\host-build\bin\MouJig.NativeEngineCheck\release\MouJig.NativeEngineCheck.exe' power` | One idle system sleep request. |
   | Keep Awake with display retention | `& '.\artifacts\mj-h01-4\host-build\bin\MouJig.NativeEngineCheck\release\MouJig.NativeEngineCheck.exe' power --display` | One idle system sleep request and one idle display request. |
   | Mouse Jiggler | `& '.\artifacts\mj-h01-4\host-build\bin\MouJig.NativeEngineCheck\release\MouJig.NativeEngineCheck.exe' mouse` | One small horizontal cursor movement per eligible attempt, with the first attempt after 30 seconds. |
   | Keep Awake consecutive sessions (KA-06) | `& '.\artifacts\mj-h01-4\host-build\bin\MouJig.NativeEngineCheck\release\MouJig.NativeEngineCheck.exe' power --twice` | Two sessions in the same process and engine, each with one system request. Allow up to 240 seconds of Running across both sessions. Ctrl+C also cancels any remaining session. |

   Every Keep Awake run keeps the process open for 15 seconds after cleanup so a second console can verify release while the host PID is still alive. In KA-06, collect that evidence before the second start and again before exit. Record `$LASTEXITCODE` immediately after the command exits. `0` requires a clean `Stopped` snapshot after Ctrl+C or expiration for every planned session. `1` covers an incomplete or skipped session, a fault, failed cleanup, or unexpected early completion. `2` means invalid arguments. Use the scenario-specific observations to determine PASS, including when the host exits with `0`.

### Essential runs for owner authorization

Confirm the Windows 11 x64 test machine, active physical console, unelevated standard-user host and innocuous foreground window. Use a separate PowerShell console for read-only power diagnostics. Record the baseline with `powercfg.exe /a` and `powercfg.exe /requests` before the first run. Use the existing host from the repository root when it was built from the same product tree. Set its path without starting a session.

```powershell
$checkExe = '.\artifacts\mj-h01-4\host-build\bin\MouJig.NativeEngineCheck\release\MouJig.NativeEngineCheck.exe'
```

Once the owner explicitly authorizes the rows, execute each command individually. The first three rows each create real power requests. The last three each permit cursor movement on eligible intervals. The previous table lists the expected Windows requests and motion settings. Keep every run within the engine deadline. Ctrl+C in the host console requests Stop, waits for cleanup and cancels any remaining session in `--twice`. Capture the final snapshot and `$LASTEXITCODE` for each command.

| Run | Exact command | Observation and stop |
| --- | --- | --- |
| KA-01, KA-02, KA-03, KA-07, KA-08 | `& $checkExe power` | At most 120 seconds Running. Capture `SYSTEM`, check absence of host `DISPLAY` and observe the idle pointer. Stop with Ctrl+C, then capture release while the process is still alive. |
| KA-04, KA-05 | `& $checkExe power --display` | At most 120 seconds Running. Capture `SYSTEM` and `DISPLAY`, let the session expire and capture both releases during the 15-second post-stop window. |
| KA-06 | `& $checkExe power --twice` | At most 240 seconds Running across two sessions. Let both expire. Capture `SYSTEM` while each is active and check that the host's request is absent between sessions and before exit. |
| MJ-01, MJ-02, MJ-03, MJ-08, MJ-10 | `& $checkExe mouse` | At most 120 seconds Running. Capture power baseline and a sample with the host active. Return focus to the test window in time for the 10-second idle threshold before the first interval. Observe real displacement after the full 30-second first interval. Stop with Ctrl+C after observing movement, and watch for another 30 seconds after cleanup. Check power again. |
| MJ-04, MJ-09 | `& $checkExe mouse` | At most 120 seconds Running. Use benign keyboard or pointer activity near the first interval, then a drag or capture near a later interval. Observe an idle interval afterward. Let the session expire and observe for another 30 seconds after cleanup. |
| MJ-05 | `& $checkExe mouse` | At most 120 seconds Running. Place the pointer near each horizontal edge of the same monitor on separate eligible intervals. Allow at least 10 seconds idle before each observed attempt. Stop with Ctrl+C after both observations. |

Record human input and console focus changes on the mouse timeline. Capture power diagnostics early enough to restore the test window and the idle window before observing movement. If a result is inconclusive, record the missing evidence and confirm authorization for a repeat before starting one. The essential runs leave the current Windows power plan, display configuration and security settings in place. Separate authorization covers each disruptive action in the additional cases.

### Keep Awake scenarios

1. Record `powercfg /a` and `powercfg /requests` at baseline. Use a separate diagnostic console if inspecting requests requires elevation. Keep the test host under the standard account.
2. During each run, verify the `MouJig.NativeEngineCheck.exe` process and the `MouJig Keep Awake session` reason under `SYSTEM`. Verify `DISPLAY` exists for the run with `--display`. During the 15-second observation window, check that the test process's entries disappear while it is still alive. Confirm that a Keep Awake session produces no cursor motion. A registered request is evidence of registration. To claim that Windows prevented idle sleep, observe the idle timeout separately.
3. Observe idle timeout with settings and a finite test duration that allow the comparison. Exercise explicit Sleep, console lock, and shutdown in separate runs. Compare AC and Modern Standby on battery where available. Record whether explicit Sleep removes the requests and separate Windows power policy from what the strategy requests. Leave Windows power policies and other applications' requests untouched. [Powercfg diagnostics](https://learn.microsoft.com/en-us/windows-hardware/design/device-experiences/powercfg-command-line-options#requests) · [Windows power limitations](../adr/ADR-004-native-windows-integration.md#windows-limits)

### Mouse Jiggler scenarios

1. Focus a harmless test window, release mouse buttons, and place the pointer well inside a monitor. Observe the first attempt after the default 30-second delay. Observe subsequent eligible attempts and record direction and actual screen displacement using a passive observation method such as a camera or a capture that includes the cursor. Compare observations with the 2-pixel nominal request and check for cursor motion only. Compare `powercfg /requests` with baseline.
2. Repeat with ordinary movement or typing near an interval, then with mouse capture or a drag in the test window. Confirm that these interactions suppress the attempt when detected. Observe the next eligible idle interval and note any interaction the heuristic misses.
3. Test the left and right edges and monitor gaps, including a secondary monitor left of or above the primary, mixed scaling, and a display topology change between attempts. Compare pointer acceleration enabled and disabled where feasible and record the settings. Note skips, drift, clipping, and boundary anomalies. Restore the test environment's original settings.
4. In separate runs, span an interval during console lock, a user switch, or a disconnected or remote session. On the test machine, observe Windows handling of an elevated foreground or a secure consent desktop while the host remains standard user. Record visible motion and any insertion fault. An interval without visible motion can also be an accepted event with no measurable displacement. Leave protected desktops and permissions under Windows control.
5. Keep the test window visible and observe for at least one further interval after Stop and expiration. Record any motion and the final position. Stop submits no restoration. If motion coincides with Stop, record its timing because Windows may deliver a previously accepted event after the stop signal.

Keep these runs outside automated CI. The [API decision](../adr/ADR-004-native-windows-integration.md#mouse-jiggler-decision) describes the desktop and activity probes.

## MJ-H02.1 Desktop verification

- Keep the 91 baseline cases. Desktop coordination tests use prepared strategy doubles and a virtual clock. They exercise settings for consecutive sessions, concurrent admission, startup cancellation, expiration, stale commands, elapsed hours, fault recovery, and close with delayed or failed cleanup. A reflection check verifies that Desktop declares no native imports.
- Run the [README gates](../../README.md#build-and-test) and validate the TRX. Windows Actions builds and tests branch and pull request commits. It does not launch the shell or request native input or power.
- For the owner-approved stopped-state smoke, launch Release, verify Mouse Jiggler and its defaults, and use the keyboard to change interval, nominal movement and duration. Select Keep Awake and toggle display retention while Stopped. Close the window and check that its process exited. Record the available system appearance and capture the two modes. [R1 UX contract](../design/DESKTOP_UX_CONTRACT.md)
- Reserve actual activation through Desktop for a separately authorized run. With one mode at a time, observe Starting or Running, confirm choices lock, and stop or close the active window. For Keep Awake, compare owned power requests before activation and after cleanup. For Mouse Jiggler, observe one eligible interval and one further interval after stopping. Keep the four H03 cases and full hardware matrix outside this smoke.
- `Name` and `AccessibleName` prepare the window for keyboard and assistive use. The owner's future E2E work can verify how identifiers are exposed for its target framework and configurations. The delivery report records observations from the local Windows build.

## MJ-H02.2 tray and lifetime verification

- Keep the 101 H02.1 cases. Use strategy doubles and a virtual clock to check that minimize and restore preserve the session, that window and tray use one command and settings path, and that close handles cancellation, reentrancy and unresolved cleanup.
- Use unique names for local mutex and pipe tests. Exercise simultaneous admission, abandoned ownership, acknowledgement after UI dispatch, invalid or missing IPC, shutdown cancellation and reopening the channel. Test message framing on a real per-user pipe with a double for the Windows session check. Inspect the production ACL separately and cover the native session decision with the interactive second-launch smoke. CI runs without activating an engine.
- In a stopped-state interactive Release smoke, verify the app icon, notification icon and menu, minimize and restore, and relaunch with the first instance hidden. Check the tray Exit and process termination. Leave Windows preferences unchanged. Select the current session action only in a separately authorized native tray run. [Desktop UX contract](../design/DESKTOP_UX_CONTRACT.md) · [Delivery evidence](../delivery/mj-h02-2/DELIVERY_REPORT.md)

## MJ-H02.3 settings and persistence verification

- Preserve the 120 MJ-H02.2 test cases. Use temporary directories for schema round trips, indefinite duration, malformed and unsupported files, denied I/O, interrupted commits and stale writers. Verify that the settings file and the effective Windows integrations remain consistent after a failed transaction.
- Use doubles for startup and hotkey conflicts, replacement, release and rollback. Check approved native signatures structurally. Ordinary tests acquire only temporary files and in-memory resources.
- Smoke Release with process-local `LOCALAPPDATA` pointing to an isolated directory. Check Stopped, Settings controls, keyboard focus, Save, Cancel, Restore defaults, relaunch with saved choices and final process Exit. Keep both Windows integrations disabled. Real logon, startup registry changes and global shortcut registration require separately authorized Windows runs.

## MJ-H02.5 desktop integration review

- Preserve the 171 baseline test names by comparing the full baseline and review TRX results. Apply the [README gates](../../README.md#build-and-test), audit resolved direct and transitive production dependencies, audit native imports, and verify the eleven runtime ICOs, original brand archive and documentation links.
- Use the [desktop integration matrix](DESKTOP_INTEGRATION_MATRIX.md) for cross-surface interactions. Reuse approved evidence for native engine activation, DPI, high contrast, Designer and the dark Explorer notification area. Use an isolated Release smoke for persistence and the normal second-launch path, with startup and the global shortcut disabled.
- Exercise the window, tray and hotkey dispatcher with managed strategies and doubles. Use a virtual clock where necessary and keep diagnostics outside the distributed executable. Keep graphical diagnostics outside the automatic CI workflow.
- Collect speech evidence for REV-26 and a real light Explorer observation for REV-27. Record the original Windows state and verify its restoration after the separately authorized checks. Use the [visual matrix](VISUAL_ACCESSIBILITY_MATRIX.md) to track each result and the [R1.1 freeze review](../design/DESKTOP_UI_FREEZE_R1_1.md) to record the acceptance boundary.

## MJ-H03 review inventory

| Review | Evidence and assigned milestone |
| --- | --- |
| REV-21 | H03.2 measured the presentation callback and UI dispatch in Stopped, managed Running and controlled transitions. [Performance matrix](PERFORMANCE_RESOURCE_MATRIX.md) |
| REV-23 | H03.2 observed successful default builds and reproduced the error signature with a known holder on a disposable copy. The original intermittent lock remains open. [Investigation](PERFORMANCE_RESOURCE_MATRIX.md#rev-23--original-incident-not-reproduced) |
| REV-24 | Measure physical cursor displacement after a tray-initiated session under an eligible interval. [Prior tray result](../delivery/mj-h02-2/DELIVERY_REPORT.md#rev-24--physical-cursor-displacement-during-tray-initiated-session-not-confirmed) |
| KA-09 and KA-10 | Observe battery and AC behavior, then lock, Sleep and shutdown. Independently verify the effect of Keep Awake on automatic system suspension with controlled Windows power settings. |
| MJ-06 and MJ-07 | Exercise multimonitor topology, mixed DPI and pointer configuration in motion tests. [Native matrix](NATIVE_VALIDATION_MATRIX.md) |
| Windows logon | In the H04 lab, observe the opt-in startup entry taking effect at Windows sign-in and verify the new process opens Stopped. [Startup ADR](../adr/ADR-012-windows-startup.md) |
| Reliability, concurrency and security | H03 covers contention, transitions, fault and release paths, and D.1 standard-user same-account and same-session Restore. H04 D.2 covers live cross-account, cross-session, remote and offline boundaries. |
| Soak and performance | Record 8- and 24-hour runs, CPU, working set, private bytes and resource counts, with the host and measurement method recorded. |

Disruptive, native and long-running H03 campaigns require their own execution record and the applicable owner authorization.

The [roadmap](../architecture/ROADMAP.md) assigns this inventory across H03 and H04. H03.1 covers managed reliability and fault injection, source review, and temporary same-account IPC. H03.2 owns responsiveness, profiling and REV-23. H03.3 owns the remaining physical and disruptive scenarios and records the accepted D.1 scope. H03.4 owns the six remaining native profiling repetitions and the separate soak runs. H03.5 reviews H03 evidence and carries the open D.2 items into the H04 lab campaign before 1.0.0 approval. [H03.1 verification matrix](RELIABILITY_SECURITY_MATRIX.md) · [H03 risk register](H03_RISK_REGISTER.md)

Run H03.3 against the isolated production Release with the authorized Windows operator. Its [execution protocol](H03_NATIVE_EXECUTION_PROTOCOL.md) defines per-block approvals, evidence and recovery. The [scenario matrix](H03_NATIVE_HARDWARE_MATRIX.md) keeps hardware and manual outcomes outside automatic CI and references the inherited evidence.

Block B separated valid samples, visibility mismatches, verified Stop and verified Exit by process. PERF-05 completed all three repetitions. The approved B.2 functional result fulfills the prerequisite for further native scenarios while the historical PERF-06-2 cause remains unconfirmed. Block C groups REV-24 with MJ-06 and MJ-07. H03.4 needs two valid repetitions each for PERF-03, PERF-04 and PERF-06 in a separate approved short campaign. [Production evidence](../delivery/mj-h03-3/data/BLOCK_B_EVIDENCE.md) · [Block B.2 evidence](../delivery/mj-h03-3/data/BLOCK_B2_EVIDENCE.md)

H03.2 uses an external sampler and a separate managed diagnostic host. The [measurement protocol](PERFORMANCE_MEASUREMENT_PROTOCOL.md) records the method, CPU normalization and bounded authorization for native active profiling. The [performance matrix](PERFORMANCE_RESOURCE_MATRIX.md) links the measured data. Local timing and resource observations remain outside the ordinary CI assertions.

## Future coverage

| Test type | Scenarios and evidence | When |
| --- | --- | --- |
| Architecture | Expand dependency checks for evaluated imports if introduced. Keep WinForms and native entry points outside the inner modules. Review direct and transitive production dependencies. | MJ-H01 onward |
| Integration | Repeat controlled native scenarios with the functional desktop application and broaden Windows configuration coverage. Verify native failure reporting, request acquisition and release, and user sleep, lock and shutdown behavior. | MJ-H03 |
| Native tray integration | Close REV-24 by passively sampling physical cursor coordinates across an eligible interval after starting Mouse Jiggler from the tray. Record the horizontal displacement if measured. An idle-counter reset alone is insufficient evidence. [H02.2 evidence](../delivery/mj-h02-2/DELIVERY_REPORT.md#rev-24--physical-cursor-displacement-during-tray-initiated-session-not-confirmed) | MJ-H03 |
| UI | Check the default stopped state, start and stop, elapsed time, tray, explicit Exit, keyboard navigation, screen readers, scaling and mixed DPI. Select an automation tool only after controls and acceptance flows stabilize. | MJ-H02, MJ-H03 |
| Reliability | Run repeated and concurrent transitions, stop during waiting or an operation in flight, inject failures before and after resource acquisition, and verify cleanup on Exit. Run 8- and 24-hour soak sessions. | MJ-H03 |
| Performance | Measure CPU and memory for stopped state and each mode on a recorded machine. Report CPU normalization, interval, desktop setup, working set and private bytes, and resource counts. Evaluate the 1% CPU and aspirational 50 MB RAM targets using the observed data. | MJ-H03 |
| Exploratory | Exercise monitor changes, negative origins, DPI scaling, different power configurations, rapid interaction, permission failures and interrupted shutdown. Capture Windows, hardware and build versions. | MJ-H03 |
| Security | Confirm standard-user execution, scope of native calls, offline behavior, absent runtime data collection, no unexpected input, package integrity and resource cleanup. Use isolated Windows test sessions for tests that intentionally exercise native behavior. | MJ-H03, MJ-H04 |

Use fakes to test stop, concurrent start, scheduling and exception paths before exercising the Windows adapters. Check that stopping cancels and drains owned work, that power requests are cleared through the correct ownership mechanism, and that failures do not leave a session active indefinitely. Record native release and cleanup observations separately from managed assertions.
