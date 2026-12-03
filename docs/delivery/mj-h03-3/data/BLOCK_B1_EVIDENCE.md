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
