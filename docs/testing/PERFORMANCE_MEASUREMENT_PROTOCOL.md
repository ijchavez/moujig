# MJ-H03.2 performance measurement protocol

Use a standard interactive Windows session, the SDK in `global.json`, and a Release build from the recorded source SHA. Run one target at a time. Preserve the existing power plan, display settings, appearance, background applications, and user data. Every trial starts with isolated data and startup and the global shortcut off. Test tools are outside the product solution.

## Stable and transition workloads

| Workload | What runs | Window and repetitions |
| --- | --- | --- |
| PERF-01/02 | Framework-dependent production apphost in Stopped, visible and hidden in the notification area. | Each scenario uses three fresh processes, 15 seconds of warm-up, and 45 seconds sampled once a second. Exclude sampler startup and configuration from the window. |
| PERF-03–06 managed | Diagnostic host using the release WinForms UI and engine with cancellable managed strategies. Run Mouse visible and hidden, then Keep Awake visible and hidden. | Three fresh processes each, 10 seconds of warm-up and 30 seconds sampled once a second. A 30-second window covers about 120 presentation ticks with the 250 ms timer. |
| PERF-07/08 | Managed host. Alternate modes over 30 Start/Stop cycles. Perform six Settings Cancel, About Stopped, and About Running passes. | External checkpoint observations follow each Stop, and observe each modal both open and closed. |
| PERF-09 | Instrument the managed host's existing presentation timer callback and post work to the UI context during controlled transitions. | Record each callback, timer cadence, visible/hidden label and tray changes. Separate asynchronous acquisition and cleanup gates from UI dispatch. |
| PERF-10 | Start, ping, secondary Restore and normal Exit in production. Complete a pending operational edit during managed Exit. | Label the first recorded launch and later fresh processes. Leave OS caches intact. |
| PERF-11 | Build the normal solution output and investigate any original lock. A disposable control may hold its own apphost open during an isolated build. | Record both outcomes individually. The positive control cannot identify the historical lock owner. |

These shorter windows keep the sequential interactive campaign bounded. For Stopped, 45 seconds samples about 180 timer ticks per run. Managed strategies add no native work cadence and the 30-second window is for GUI profiling. These windows characterize short-term behavior with three process starts. H03.4 owns long-run measurements.

If a mixed dialog sequence shows resource growth, isolate each dialog type in a fresh process. Warm for five seconds, then take an initial count, observe ten open/close cycles with a 750 ms pause, and sample again after 2, 5, and 15 seconds of idle. Apply the same idle snapshots after a fresh 30-cycle session sequence. This adds a bounded observation without forcing a collection or changing the process working set.

The managed controller also supports `-Workload Resources -ResourceScenarios resources-about-stopped -DialogCycles 30` for the extended dialog observation. Add `-SecondaryDisplay` to place only the diagnostic form on an existing secondary monitor. Verify the actual window DPI in the readiness record. The probe checks form disposal and records natural GC counts beside the checkpoint sequence.

## Native profiling authorization

The four production Running workloads require explicit owner authorization for this profiling run. Ask for the visible and tray-hidden configurations of both modes, three fresh processes per configuration, a 10-second warm-up and a 65-second measurement window. Set a maximum of 90 seconds of active time per session, 18 minutes total active time, and a 25-minute campaign budget. Mouse Jiggler uses 30 seconds and 2 px nominal motion. Keep Awake leaves display retention disabled. Use an isolated Release copy and only the app's ordinary Start/Stop controls. Observe Running before warm-up, verify stable visibility, stop explicitly, check Stopped and restored editability, then exit and verify that the owned PID terminated. Document any failure or denied native eligibility. If Windows or the controller cannot confirm Stop, follow the existing coordinated cleanup path and end the campaign. Keep active power or motion effects, hardware validation, disruptive operations, and cross-user security validation within their separately approved scopes.

## Sampling and calculations

The out-of-process PowerShell collector opens the specific owned process, refreshes it once per sample, and reads total CPU seconds, working set bytes, private bytes, handles, threads and the GDI/USER counts. The window handle is validated against the target PID. The collector records monotonic seconds, UTC, observed visibility, the collector PID and CPU seconds, sample cost, and machine CPU ticks. `GetGuiResources` is declared in the diagnostic helper and uses the borrowed process handle owned by the managed Process object. A zero result for this loaded WinForms target is marked unavailable. Machine load is the busy fraction derived from system idle and total tick deltas. This avoids collecting a personal process inventory. [GetGuiResources](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getguiresources) · [GetSystemTimes](https://learn.microsoft.com/en-us/windows/win32/api/processthreadsapi/nf-processthreadsapi-getsystemtimes)

For each valid adjacent pair, use `100 × Δprocess CPU seconds / Δmonotonic seconds` for single-core-equivalent CPU. Divide by the host logical processor count for machine-normalized process CPU percent. The window average uses cumulative delta divided by cumulative matched duration. Report interval median, nearest-rank P95 and max separately. Exclude only invalid pairs, with reason and count retained. Use decimal MB, where 50 MB is 50,000,000 bytes, and show working set and private bytes independently. Compare initial, warm-up boundary, range, median, P95, max and final snapshots. Resource counts can change when Windows or WinForms populates caches on first use. A short stable series alone does not rule out a long-run leak.

## Reproduce the run

Use a fresh artifacts directory for each run and keep any prior logs. Run the documented Release build before starting the sampler. Copy the full production output into an unused local folder to separate the executable image from normal build targets.

```powershell
dotnet restore MouJig.slnx
dotnet build MouJig.slnx --configuration Release --no-restore
$copy = New-Item -ItemType Directory -Path artifacts/profile-copy
Copy-Item -LiteralPath (Get-ChildItem src/MouJig.Desktop/bin/Release/net10.0-windows -File).FullName -Destination $copy.FullName
./tools/performance/Invoke-StoppedProfile.ps1 -Executable (Join-Path $copy.FullName MouJig.exe) -OutputDirectory artifacts/profile-stopped
dotnet build tools/performance/ManagedProfile.csproj --configuration Release --artifacts-path artifacts/profile-managed-build
$probe = 'artifacts/profile-managed-build/bin/ManagedProfile/release/MouJig.UnitTests.exe'
./tools/performance/Invoke-ManagedProfile.ps1 -Executable $probe -OutputDirectory artifacts/profile-managed
./tools/performance/Test-ExecutableSharing.ps1 -OutputDirectory artifacts/profile-lock-control
```

Use files under the evidence directory to independently recompute the statistics reported in the [performance matrix](PERFORMANCE_RESOURCE_MATRIX.md). The default controller checks for a prior MouJig process before running the production suite. It signals normal closure only to windows owned by its launched PIDs. Historical build locks can be worked around by using the same `--artifacts-path artifacts/<new-path>` in restore, build and test. [Local build instructions](../../README.md#build-and-test)

For the two hidden A/B cases, build the diagnostic host against each recorded source SHA, use genuinely separate output directories and select `-Workload Stable -SteadyScenarios @(4,6)`. The harness and process sampler stay outside `MouJig.slnx`. The distribution in H04 has its own later performance evidence.
