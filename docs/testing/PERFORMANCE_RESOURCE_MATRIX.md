# MJ-H03.2 performance and resource matrix

The measured production source is `4c361679dc088427f5007612b4b4c9d507241538`, the approved merge of PR #12. Its Windows CI passed. The production executable is framework-dependent Release x64. Managed workloads use a separate diagnostic apphost built in Release against the same Desktop and Application code with cancellable strategies and a startup registry double. The managed host omits production single-instance and Restore composition and adds diagnostic observers. [Baseline CI](https://github.com/ijchavez/moujig/actions/runs/47158946626) · [Protocol](PERFORMANCE_MEASUREMENT_PROTOCOL.md)

## Host and sampling

Windows 11 Home 26H2 build 26300.10075, x64, Intel Core i9-14900HX, 24 cores, 32 logical processors and 68,413,153,280 bytes of physical memory. The SDK is 10.0.404, with .NET and Windows Desktop runtime 10.0.15. The host was on AC with the Balanced power plan. Active AC sleep and display-off timers were set to 0 seconds by the existing plan. The desktop had three displays, a primary at 2560 × 1600 with 125% scale and two at 1920 × 1080 with 100% scale. Window measurements included 96 and 120 DPI. The managed diagnostic observed dark application appearance, a dark tray palette and high contrast off. The Windows settings and existing background workload were left in place. Trial times, executable paths and PIDs are in the evidence. [Environment snapshot](../delivery/mj-h03-2/data/environment.json)

## Stopped production results

All six trials supplied 47 rows each, including the initial snapshot and 46 measurement samples. All were valid. The measurement span was 44.97–45.00 seconds per trial. CPU average is weighted by the measured interval. Interval percentiles pool each scenario's three trials and use nearest-rank P95. Each cell follows **average / median / P95 / max**.

| Scenario | Windows measured | CPU seconds over all windows | Percent of one logical core | Percent of machine |
| --- | ---: | ---: | --- | --- |
| PERF-01 visible Stopped | 3 | 0.10938 | 0.08104 / 0 / 1.52419 / 1.57175 | 0.00253 / 0 / 0.04763 / 0.04912 |
| PERF-02 hidden Stopped | 3 | 0.07813 | 0.05788 / 0 / 0 / 1.57681 | 0.00181 / 0 / 0 / 0.04928 |

CPU met RNF-01 for the measured Stopped workloads on this host. The cumulative time is quantized in the observations, so a zero interval delta can coexist with small nonzero average CPU. Background load varied, with total machine CPU P95 of 14.06% and 16.15% in the visible and hidden workloads. The out-of-process collector's per-sample P95 was approximately 20 ms in these workloads. It accumulated 1.31–2.77 CPU seconds per 45-second window, accounted separately from the target.

| Scenario | Working set MB min / median / P95 / max | Private MB min / median / P95 / max | Handles min–max | Threads min–max | GDI min–max | USER min–max |
| --- | --- | --- | --- | --- | --- | --- |
| PERF-01 | 69.25 / 70.93 / 72.07 / 72.08 | 21.85 / 22.36 / 23.60 / 23.61 | 365–393 | 12–16 | 42–50 | 63–65 |
| PERF-02 | 68.23 / 70.80 / 71.09 / 71.09 | 21.26 / 21.61 / 21.91 / 21.91 | 363–393 | 12–16 | 32 | 63–65 |

Initial working sets ranged from 65.72 to 69.44 MB. They increased during warm-up and stayed within 0.05 MB of each trial's warm-up boundary at the end. Private bytes ended within 0.14 MB of that boundary. The measured Stopped working sets were 18.23–22.08 MB above the 50 MB aspiration. Private bytes were below it. The visible and hidden groups contain different window placements, including a 96 DPI visible trial, so these are observations by configuration without a causal estimate of savings.

## Managed active baseline

Each scenario supplied 96 valid rows across three fresh diagnostic processes. The 32 rows per process include one initial snapshot and the 31 measurement samples. The timed spans ranged from 29.98 to 30.00 seconds. All processes ran at 96 DPI and each reported one Start, one cleanup, Stopped and normal Exit. Total machine CPU P95 across the four scenario groups was 14.60–17.60%. Sampler per-sample P95 was 11.58–13.45 ms, and the sampler accounted for 1.42–1.59 CPU seconds per window in its own process.

| Managed scenario | CPU seconds | Percent of one logical core, avg / median / P95 / max | Percent of machine, avg / median / P95 / max |
| --- | ---: | --- | --- |
| PERF-03 Mouse visible | 1.90625 | 2.11829 / 0 / 12.55609 / 28.24116 | 0.06620 / 0 / 0.39238 / 0.88254 |
| PERF-04 Mouse hidden | 0.87500 | 0.97236 / 0 / 3.14217 / 10.99299 | 0.03039 / 0 / 0.09819 / 0.34353 |
| PERF-05 Keep Awake visible | 2.25000 | 2.50051 / 0 / 15.48411 / 28.17546 | 0.07814 / 0 / 0.48388 / 0.88048 |
| PERF-06 Keep Awake hidden | 0.78125 | 0.86852 / 0 / 3.14307 / 14.16035 | 0.02714 / 0 / 0.09822 / 0.44251 |

| Managed scenario | Working set MB min / median / P95 / max | Private MB min / median / P95 / max | Handles | Threads | GDI | USER |
| --- | --- | --- | --- | --- | --- | --- |
| PERF-03 | 86.99 / 89.26 / 91.75 / 91.94 | 32.09 / 33.46 / 34.37 / 34.55 | 367–395 | 11–14 | 58 | 69–71 |
| PERF-04 | 88.93 / 93.71 / 97.37 / 97.39 | 34.54 / 39.03 / 42.37 / 42.41 | 366–370 | 11–14 | 56 | 69 |
| PERF-05 | 84.12 / 85.64 / 86.51 / 86.60 | 29.51 / 30.70 / 31.26 / 31.38 | 364–369 | 11–14 | 58 | 60 |
| PERF-06 | 85.56 / 88.40 / 90.65 / 90.90 | 31.15 / 33.74 / 35.87 / 36.05 | 364–370 | 11–14 | 55 | 60 |

| Managed scenario | Initial working set / private MB ranges | Warm-up working set / private MB ranges | Post-Stop and restored working set / private MB ranges | Post-Stop handles / threads / GDI / USER |
| --- | --- | --- | --- | --- |
| PERF-03 | 76.56–77.01 / 23.96–24.47 | 86.99–89.17 / 32.09–32.40 | 92.46–94.50 / 35.52–35.79 | 394–419 / 16–18 / 67 / 75–77 |
| PERF-04 | 78.41–85.06 / 25.31–31.71 | 88.93–89.32 / 34.54–34.96 | 102.04–102.53 / 43.11–43.56 | 419 / 18 / 67 / 76 |
| PERF-05 | 74.44–74.83 / 21.83–22.21 | 84.12–84.62 / 29.51–30.02 | 88.41–89.02 / 31.84–32.35 | 391–393 / 16–17 / 65 / 65–66 |
| PERF-06 | 75.22–82.85 / 22.24–29.55 | 85.56–85.82 / 31.15–31.37 | 96.88–97.02 / 37.92–38.16 | 414–419 / 17–18 / 64 / 66–67 |

The post-Stop snapshot includes restored controls and first-use runtime or UI work. It therefore captures a different presentation state from hidden Running. Source review and the short follow-up distinguish resource ownership from process memory caching. The owner deferred Running measurements of the real engines in the production Release.

## H03.3 production Running

Block B profiled the production x64 framework-dependent Release from `178ae4428d2c3b97acd8d1e16073bcda7491a80e`, at 120 DPI in the physical session. Twelve fresh processes used the 10-second warm-up and 65-second measurement plan. Seven valid windows met their visibility criteria. Six of those also confirmed Stopped, recovered controls and the required cleanup before Exit. The summary uses those six windows. [H03.3 hardware matrix](H03_NATIVE_HARDWARE_MATRIX.md) · [Raw samples and calculations](../delivery/mj-h03-3/data/BLOCK_B_EVIDENCE.md)

| Scenario | Complete trials | One logical core, average / P95 | Machine CPU average | Working set MB min–max | Private MB min–max | Handles / threads / GDI / USER |
| --- | ---: | ---: | ---: | ---: | ---: | --- |
| PERF-03 Mouse visible | 1 | 1.635% / 6.277% | 0.0511% | 90.17–96.82 | 32.45–38.47 | 417–443 / 15–21 / 54 / 71–72 |
| PERF-04 Mouse hidden | 1 | 0.962% / 3.190% | 0.0301% | 90.38–96.12 | 32.10–37.38 | 419–443 / 13–20 / 49 / 73–75 |
| PERF-05 Keep Awake visible | 3 | 1.611% / 4.710% | 0.0503% | 88.44–93.32 | 30.22–34.56 | 427–433 / 13–20 / 53 / 63 |
| PERF-06 Keep Awake hidden | 1 | 0.817% / 3.131% | 0.0255% | 89.35–92.86 | 30.65–33.76 | 427–433 / 13–18 / 49 / 65 |

Machine load P95 ranged from 10.86% to 14.57%. Sampler per-sample P95 ranged from 10.81 to 11.47 ms. The sampler used 1.14–1.34 CPU seconds per included window. The managed workloads reported above ran at 96 DPI for 30-second windows with a different process composition and system load. The results provide measurements for each workload and leave the cause of the differences unresolved. The sample does not close H03.2c for PERF-03, PERF-04 or PERF-06. RNF-02 remains aspirational and dialog GDI retention keeps its separate follow-up.

Block B.1 used the two authorized PERF-06 attempts. Both failed visibility and normal cleanup. The original aggregate remains authoritative. The first recovery attempt's 67 sample rows are retained, including 55 visibility mismatches. The second ended before a usable measurement window. The approved B.2 functional result supersedes the former B.1 gate for native validation and is recorded in the native matrix. PERF-06-2 retains its historical `FAIL` and unconfirmed cause. H03.2c remains open until completion or explicit review of two valid repetitions each for PERF-03, PERF-04 and PERF-06. H03.4 owns this short campaign separately from its 8- and 24-hour soaks. Block C owns independent physical evidence for REV-24. [Recovery evidence](../delivery/mj-h03-3/data/BLOCK_B1_EVIDENCE.md#december-4-resumption) · [Native matrix](H03_NATIVE_HARDWARE_MATRIX.md)

## Managed lifecycle and responsiveness

| Workload | Observed result |
| --- | --- |
| PERF-07 repeated sessions | 30 alternating managed cycles reached Running and confirmed Stop. The probe checked duplicate Start and editability at each cycle. Handles rose from 396 before the first session to a late plateau of 423. Threads ranged from 17 to 19, and GDI and USER ended at 73 and 83. Working set rose from 81.78 to 105.07 MB and private bytes from 26.51 to 44.01 MB during the short burst. |
| PERF-08 dialog resources | Six repetitions of Settings Cancel, About Stopped and About Running. USER counts dropped at each close and stabilized at 84–86 after each round. GDI rose from 73 to a post-round peak of 291, fell to 120 the next round and ended at 182. About restored its opener in all 12 observations. Settings did not restore the same button in the first probe. |
| PERF-10 managed Exit | The combined probe logged 46 successful starts and 46 cleanups. A pending operational edit persisted on close, and the owned process exited code 0. The timestamped close marker preceded process exit by about 258 ms, including process teardown and the probe's buffered evidence write. |

### Resource isolation

The second pass used four fresh diagnostic processes: 30 serial sessions in one and ten repetitions of each dialog condition in the other three. Values are snapshots at baseline, last cycle after Stop or after the dialog closed and settled, and after the 15-second idle observation. The Running About process stopped its managed session before the idle observations.

| Workload | Working set MB, initial / last / idle | Private MB, initial / last / idle | Handles initial → idle | GDI initial → last → idle | USER initial → idle |
| --- | --- | --- | --- | --- | --- |
| 30 alternating sessions | 75.59 / 103.64 / 95.57 | 23.68 / 44.07 / 35.59 | 371 → 406 | 50 → 74 → 70 | 64 → 78 |
| 10 Settings Cancel | 74.60 / 101.72 / 96.15 | 23.24 / 41.87 / 36.54 | 371 → 403 | 50 → 175 → 173 | 64 → 71 |
| 10 About Stopped | 74.92 / 94.44 / 87.03 | 23.62 / 36.77 / 29.55 | 371 → 401 | 50 → 215 → 215 | 64 → 66 |
| 10 About Running | 77.96 / 99.16 / 94.18 | 24.72 / 38.21 / 31.98 | 385 → 436 | 65 → 227 → 265 | 72 → 76 |

All 30 dialog closes returned focus to MainForm in the isolation pass. About returned focus to its opener in 20 of 20. Settings Cancel returned focus elsewhere in MainForm in 10 of 10. The session pass reached a late plateau and recovered some memory and GUI objects without intervention. Process USER counts fell after close, while the GDI count remained above its initial value at 15 seconds. The mixed dialog run also showed a drop of over 150 GDI objects during repeated use. Those observations establish incomplete short-term GDI return, with ownership and eventual resource trends still open.

Source review checked both dialogs' owned fonts, the action bitmap replacement, the icon cache and disposal, temporary drawing pens and brushes, timer component lifetime, and static SystemEvents subscription removal. The observed process-level counts do not identify the owners of the remaining GDI objects. [Settings and About ownership](DESKTOP_INTEGRATION_MATRIX.md#resource-ownership-review) · [Risk register](H03_RISK_REGISTER.md)

Two 30-cycle About Stopped probes verified disposal of every form at return and recorded natural collections. At 96 DPI the initial GDI count was 50. Settled counts reached 425 after cycle 24 and fell to 80 in cycle 25 as the first generation-0 collection occurred. They rose to 155 by cycle 30 and stayed at 155 through the 15-second idle snapshot. At 120 DPI the count started at 42 and stayed at 59 after cycles 5–30 and through the idle snapshot, with zero reported managed collections. Both probes restored focus and exited normally. These results show different retention on the observed monitor placements and a recovery coinciding with natural collection in the 96 DPI run. The per-process counters leave individual object ownership and a causal DPI effect unestablished.

The UI dispatch measurement starts on a worker and ends when the callback executes on the UI thread. It samples the actual WinForms synchronization path. The strategy gates keep Starting and Stopping observable during the callbacks.

| Phase | Samples | Median ms | P95 ms | Max ms |
| --- | ---: | ---: | ---: | ---: |
| Stopped dispatch | 30 | 0.152 | 0.936 | 1.633 |
| Starting dispatch | 30 | 0.091 | 0.438 | 0.472 |
| Running dispatch | 30 | 0.144 | 0.827 | 0.937 |
| Stopping dispatch, cleanup still held | 30 | 0.212 | 0.543 | 0.871 |
| Start dispatch to acquisition entry | 10 | 21.570 | 26.260 | 26.260 |
| Acquisition released to Running return | 10 | 4.933 | 10.098 | 10.098 |
| Stop dispatch to cleanup entry | 10 | 10.013 | 14.256 | 14.256 |
| Cleanup released to Stopped return | 10 | 39.792 | 49.903 | 49.903 |

The last four rows include command work and subsequent UI continuations where applicable. They exclude the intentional duration of the controlled gates. With ten samples, nearest-rank P95 equals the maximum. All dispatch samples completed while the corresponding phase was held. The data supports RNF-04/05 for these controlled paths.

## REV-21 — presentation callback cost

The probe measured the existing 250 ms timer handler using timestamp pairs on the UI thread. Each row includes all callbacks in the indicated phase, including diagnostic warm-up. Elapsed label events occur approximately once per second while Running. The tray receives a display value on every measured tick and skips equal status, menu and icon values. The icon and menu columns reflect changes during the timed callback. Command-triggered transitions also render outside that callback.

| Presentation phase | Ticks | Median interval ms | Median / P95 / max callback ms | Elapsed text changes | Icon / menu changes |
| --- | ---: | ---: | --- | ---: | --- |
| Stopped visible | 28 | 249.493 | 0.080 / 0.488 / 2.392 | 0 | 0 / 0 |
| Stopped hidden | 28 | 249.212 | 0.047 / 0.068 / 0.207 | 0 | 0 / 0 |
| Mouse visible | 490 | 249.043 | 0.378 / 2.644 / 10.016 | 120 | 0 / 0 |
| Mouse hidden | 493 | 249.038 | 1.202 / 2.996 / 8.571 | 123 | 0 / 0 |
| Keep Awake visible | 491 | 249.253 | 0.346 / 2.162 / 6.243 | 122 | 0 / 0 |
| Keep Awake hidden | 492 | 249.251 | 0.869 / 2.153 / 7.285 | 122 | 0 / 0 |

The larger hidden Running callback cost led to an inspection of `ElapsedTimeLabel.Visible`. With MainForm hidden, WinForms reports effective visibility as false. Assigning true again to the label can enter `SetVisibleCore` and ask Windows to update the child window and perform layout. The new managed regression observed two visibility events in two hidden refreshes on the baseline while the elapsed text correctly advanced. The correction records the requested visibility and changes the control only when that value changes. It retains the scheduled refreshes, text and accessibility updates. [WinForms 10.0.15 source](https://github.com/dotnet/winforms/blob/v10.0.15/src/System.Windows.Forms/System/Windows/Forms/Control.cs#L9563-L9637) · [Regression](../../tests/MouJig.UnitTests/DesktopAppearanceTests.cs) · [MainForm](../../src/MouJig.Desktop/MainForm.cs)

### Comparison after the visibility fix

The comparison used source `6779788dccd7d5f5d665e00673a6b8e6ce25908f` and the same sampler, callback observer, workload, 10-second warm-up, and 30-second timing window. The six fresh processes produced 192 valid resource rows. Five windows used the baseline's 96 DPI. One Keep Awake trial used 120 DPI, and all tables include it. The two individually matched Keep Awake trials had median timer work of 0.057 and 0.073 ms. The three baseline Keep Awake medians ranged from 0.675 to 1.005 ms. All six probes confirmed Stopped and the elapsed label was visible with the expected text after restoring the window.

| Hidden managed scenario | Callback median / P95 / max before, ms | Callback median / P95 / max after, ms | Median timer interval after, ms | Elapsed updates after |
| --- | --- | --- | ---: | ---: |
| PERF-04 Mouse | 1.202 / 2.996 / 8.571 | 0.057 / 2.363 / 12.142 | 249.344 | 125 in 504 ticks |
| PERF-06 Keep Awake | 0.869 / 2.153 / 7.285 | 0.057 / 2.017 / 4.265 | 249.299 | 123 in 499 ticks |

| Hidden managed scenario after | CPU seconds | Percent of one logical core, avg / median / P95 / max | Percent of machine, avg / median / P95 / max |
| --- | ---: | --- | --- |
| PERF-04 Mouse | 1.06250 | 1.18084 / 0 / 9.27171 / 17.21974 | 0.03690 / 0 / 0.28974 / 0.53812 |
| PERF-06 Keep Awake | 1.35938 | 1.51079 / 0 / 9.42643 / 18.82638 | 0.04721 / 0 / 0.29458 / 0.58832 |

| Hidden managed scenario after | Working set MB min / median / P95 / max | Private MB min / median / P95 / max | Handles | Threads | GDI | USER |
| --- | --- | --- | --- | --- | --- | --- |
| PERF-04 Mouse | 86.14 / 88.06 / 90.61 / 90.90 | 31.92 / 33.32 / 34.77 / 35.08 | 366–370 | 11–14 | 56 | 69 |
| PERF-06 Keep Awake | 82.91 / 84.27 / 84.93 / 85.03 | 28.64 / 29.68 / 30.17 / 30.28 | 364–369 | 11–14 | 47–55 | 60 |

Working set growth between the warm-up boundary and the last sample was 7.93–8.06 MB before and 2.17–2.27 MB after for Mouse. It was 4.98–5.12 MB before and 1.33–1.51 MB after for Keep Awake. Total process CPU averages increased in the comparison runs. Whole-machine CPU P95 was 16.50% for Mouse and 22.63% for Keep Awake. The measured improvement is in redundant UI callback work. No process-wide CPU savings are claimed.

## Startup, Restore, and normal Exit

The first recorded production trial after the smoke reached visible in 1,164 ms and returned a bounded UI message ping in 1,182 ms. The other five trials are process relaunches with existing OS caches. Three hidden secondary launches restored the primary PID and exited with code 0. The six primaries exited normally. Window visibility came from Windows and the UI ping is a message-loop operability proxy. It does not measure human input latency.

| Production operation | Samples | Min ms | Median ms | Max ms |
| --- | ---: | ---: | ---: | ---: |
| Process invocation to visible | 6 | 487 | 642 | 1,164 |
| Process invocation to successful message ping | 6 | 510 | 671 | 1,182 |
| Secondary invocation to restored primary visibility | 3 | 116 | 170 | 194 |
| Secondary invocation to observed successful IPC exit | 3 | 247 | 304 | 399 |
| Close request to primary process exit | 6 | 138 | 170 | 482 |

## REV-23 — original incident not reproduced

The usual Release solution build at this SHA succeeded. Historical H00.1 recorded MSB3027, MSB3021 and sharing error 32 without identifying the holder. H02.1 observed a further intermediate lock and a successful final default build. [H00.1 report](../delivery/mj-h00-1/DELIVERY_REPORT.md) · [H02.1 report](../delivery/mj-h02-1/DELIVERY_REPORT.md)

A separate disposable build made the apphost copy eligible while a known PowerShell PID held a read-only stream that denied write/delete sharing. The build identified that PID and returned MSB3027 and MSB3021. The same command passed after closing the stream. This is a positive control for the failure signature. The historical event remains **NOT_REPRODUCED** and its cause open. Retain isolated outputs when the standard destination is busy.

## Reviewable evidence

The CSVs keep measured values and UTC timestamps. The process ledger records the measured SHA, PIDs, lifetime and executable paths relative to the checkout. The managed metadata records the initial and final state and host observations for each trial. The measured stable windows have zero invalid or excluded samples. [Environment](../delivery/mj-h03-2/data/environment.json) · [Process lifetime](../delivery/mj-h03-2/data/process-lifetime.csv) · [Managed trials](../delivery/mj-h03-2/data/managed-environment.json)

- **Resource metrics.** The stable sample file contains 858 rows across 24 production and diagnostic process windows, including baseline and comparison builds. Checkpoints cover Stop, dialog open/close and idle snapshots. [Stable samples](../delivery/mj-h03-2/data/steady-samples.csv) · [Resource checkpoints](../delivery/mj-h03-2/data/resource-checkpoints.csv)
- **Responsiveness and dialog behavior.** Timer callbacks include monotonic timestamp, elapsed changes and tray observations. The latency file preserves individual phase samples. The dialog files preserve focus, pending Exit writes and natural GC counts. [Render callback samples](../delivery/mj-h03-2/data/render-ticks.csv) · [UI latency](../delivery/mj-h03-2/data/ui-latency.csv) · [Focus and Exit](../delivery/mj-h03-2/data/dialog-focus-and-exit.csv) · [Dialog GC observations](../delivery/mj-h03-2/data/dialog-gc.csv)
- **Build sharing control.** Command, holder PID, status before and after release, and compiler diagnostics with checkout prefix removed. [REV-23 local control](../delivery/mj-h03-2/data/rev23-control.json)
- **Corrected Release smoke.** Two short Stopped launches checked normal Exit and hidden-window Restore through a second instance. The smoke observations are separate from the measured baseline. [Corrected Release lifecycle smoke](../delivery/mj-h03-2/data/candidate-stopped-smoke.csv)
