# Block B.1 native evidence recovery

## PERF-06-2 investigation

The original 12 trials remain under [Block B evidence](BLOCK_B_EVIDENCE.md). The local copies of both original campaign controllers and of `Watch-Trial.ps1`, `ProfileProbe.cs`, `Collect-Trial.ps1` and `Observe-PowerRequests.ps1` match the [recorded SHA-256 digests](block-b/campaign.json). The continued controller ran PERF-06-2. It requested an operator Stop at the end of collection, on collector error or at its deadline cue. Its watchdog separately read the button caption and posted `BM_CLICK` at about 79 seconds. `PostMessageW` reports queuing. The button's click handler resolves the current command when the message is processed. An operator Stop before the queued message is handled can change the action to Start. [Win32 button-message behavior](https://learn.microsoft.com/en-us/windows/win32/controls/bm-click) · [Windows message queue](https://learn.microsoft.com/en-us/windows/win32/winmsg/about-messages-and-message-queues)

| UTC | Original observation |
| --- | --- |
| 20:55:12.527 | The controller cued the operator to Stop. The collector reported 67 visibility mismatches. The initial sample already showed the main window visible. |
| 20:55:16.149 | The watchdog recorded `commandPosted=true`. The trace contains no handler receipt or operator-click event. |
| 20:55:16.204 | The watchdog observed Stopped and Start available, then stopped observing. The controller captured an enabled mode control. |
| 20:55:16.480, 17.771, 19.068 | Three complete reads showed SYSTEM for the isolated executable and expected reason. DISPLAY was absent. |
| 20:55:19.284 | The controller recorded the beginning of its ordinary close flow. |
| 20:55:20.369 | The power reader started a fourth SYSTEM-positive read during the close flow. |
| 20:55:21.415, 21.679 | The trial recorded process exit with code 0. The next power read showed no own request. |

The original live observations establish the release-check failure. They provide a single Stopped confirmation before the power reads. They leave operator/watchdog overlap, a queued click, a new admission, stale presentation and real request retention as separate possible explanations for the historical sequence. The original watchdog and collector queried HWNDs, captions, metrics and visibility and did not use UI Automation to restore the window. The historical source of the visibility change remains unknown. [Watchdog](block-b/watchdog.jsonl) · [Trial summary](block-b/trial-summary.json) · [Power reads](block-b/power-requests.csv)

Source review found that the session engine awaits strategy cleanup before it publishes Stopped. Keep Awake attempts `PowerClearRequest` and checked handle closure; a cleanup exception leaves the engine Faulted and can block new admission. That ordering describes product behavior on the reviewed path. It does not fill the historic gap between the UI observation and the request snapshots. [MainForm](../../../../src/MouJig.Desktop/MainForm.cs) · [SessionEngine](../../../../src/MouJig.Application/SessionEngine.cs) · [KeepAwakeStrategy](../../../../src/MouJig.Infrastructure.Windows/KeepAwakeStrategy.cs)

## Preparation without motor activation

A disposable WinForms fixture reproduced the stale toggle deterministically. The old watchdog message was enqueued while the button represented Stop, an operator-equivalent click first changed Running to Stopped, and the queued click then changed Stopped to Running. With the operator alone and a passive observer the fixture stayed Stopped. A read-only UI Automation query of the hidden fixture preserved visibility and foreground. A separate smoke of the verified Release observed the hidden Stopped window with the Start button available and the four Keep Awake configuration controls enabled. The independent watchdog requested ordinary close and the process exited with code 0. [Fixture events](block-b1/stop-dispatch-fixture.json) · [Corrected procedure](../../../testing/H03_NATIVE_EXECUTION_PROTOCOL.md#b1-native-evidence-recovery)

In the accelerated cutoff rehearsal, a disposable window received normal Close and deliberately refused it. The watchdog reverified the disposable PID, creation, session and path before terminating it at 9.517 seconds. Exit was observed at 9.591 seconds against a 10-second fixture deadline. [Stopped smoke](block-b1/stopped-smoke-session.jsonl) · [Cutoff fixture](block-b1/watchdog-cutoff-fixture.json)

## Native execution gate

The standard interactive token received access denied from `powercfg /requests`. The separate diagnostic launch reached Windows UAC. The controller waits for its first successful read before presenting the operator with the Start sequence. At preparation closeout there were zero additional native activations and the PERF-06 verification was pending. PERF-03, PERF-04 and REV-24 remain gated on the two PERF-06 results.

## December 4 resumption

Before resuming, the active-budget calculation was moved to trial closeout and the nine motor-free fixture cases passed. The ledger includes admissions without a Running signal, exit without a confirmed Stop, observer gaps and a second admission in the same PID. No previous reader, controller, MouJig process or UAC prompt was present. Both readers for the resumption were authorized manually. Each separate reader obtained an exact-path SYSTEM/DISPLAY baseline with zero own requests before the standard-user controller enabled Start. The staged Release matched all 11 files from the verified copy. [Budget fixture results](block-b1/active-budget-fixture.json)

| Attempt | Isolated PID | Conservative active time | Result and evidence |
| --- | ---: | ---: | --- |
| PERF-06-B1-1 | 17240 | 87.592 s | `FAIL` for forced termination. Running began hidden. The main window became visible 20.93 s after the conservative Start bound. The collector kept all 67 rows, including 55 visibility mismatches. The last power read showed SYSTEM while the session had yet to reach confirmed Stopped. The watchdog observed Stopped during emergency close and then forced termination before another power read. The fresh baseline before the second attempt showed zero own requests. [State](block-b1/resume/attempt-1/session.jsonl) · [Power](block-b1/resume/attempt-1/power.jsonl) · [Samples](block-b1/resume/attempt-1/samples.csv) |
| PERF-06-B1-2 | 12520 | 8.347 s | `FAIL` for forced termination. The window was first seen visible about 1.27 s before the conservative Start bound. The controller aborted at its initial visibility check and requested Close before presenting the operator Stop cue. Running and SYSTEM were observed. A complete read initiated after process exit found zero own requests. The collector finished independently and preserved one initial visibility mismatch and 66 window-unavailable rows after exit. [State](block-b1/resume/attempt-2/session.jsonl) · [Power](block-b1/resume/attempt-2/power.jsonl) · [Commands](block-b1/resume/attempt-2/commands.jsonl) · [Samples](block-b1/resume/attempt-2/samples.csv) |

The first force ended its segment. The owner requested the remaining PERF-06 attempt. The second segment carried forward the first active charge and the original monotonic campaign start. The total was 95.939 seconds active over about 232.200 seconds of campaign time. The first segment's first Stopped observation occurred only after emergency Close. The second segment ended by process exit and its ledger counted that interval plus a 0.171-second state gap. Each forced termination followed scoped identity checks. Final inspection found zero scoped processes and no pending UAC. [First segment](block-b1/resume/attempt-1/campaign.json) · [Second segment](block-b1/resume/attempt-2/campaign.json)

The trials established SYSTEM acquisition and no own DISPLAY request during Running. They did not establish SYSTEM release with the same PID continuously alive and Stopped for 30 seconds. The two PERF-06 attempts are consumed. PERF-03, PERF-04 and REV-24 remain gated. The historical PERF-06-2 release `FAIL` and its unresolved cause are retained.

The first attempt led to a watchdog change allowing coordinated exit to finish if the session reaches verified Stopped near the cutoff. After the second attempt and the operator's report, the controller was corrected to mark early visibility mismatches invalid, ask the operator for normal Stop, and provide an operator Exit cue after the observation. The final cue changes were checked statically. Their live behavior remains unverified.
