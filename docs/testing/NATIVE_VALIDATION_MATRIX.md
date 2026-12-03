# MJ-H01.4 native validation matrix

**Status** `READY_FOR_OWNER_DESKTOP_INTEGRATION_REVIEW` on 2026-12-01. The owner authorized the six essential runs. The verified x64 host uses the product tree from main baseline `e291baf57b4f93575f292142aae872f7073a434d`. All 16 essential cases passed, eight for each engine. Four additional cases are deferred to H03. [Baseline Windows CI](https://github.com/ijchavez/moujig/actions/runs/46538095945) · [Delivery report](../delivery/mj-h01-4/DELIVERY_REPORT.md)

Use the [essential runs for owner authorization](TEST_STRATEGY.md#essential-runs-for-owner-authorization) for the exact commands, maximum duration, effects, and cancellation steps. The automated suite and the host build provide managed evidence. All matrix statuses below refer to observations from the real Windows adapters.

The [H03.3 hardware matrix](H03_NATIVE_HARDWARE_MATRIX.md) tracks new observations and prerequisites for KA-09, KA-10, MJ-06, MJ-07 and the separate automatic sleep controls. Block B observed native SYSTEM acquisition and release in four complete production trials, and recorded one post-Stop observation of SYSTEM before Exit for follow-up. The H01.4 results below remain the historical evidence from their own runs.

## Keep Awake

| ID | Coverage | Scenario and required evidence | Status |
| --- | --- | --- | --- |
| KA-01 | Essential | At 10:33:01 ART, `powercfg /a` listed S3 and hibernation, and `powercfg /requests` succeeded from the separate diagnostic console. The listing showed existing system requests and no MouJig executable or reason. The raw baseline is preserved locally. | PASS |
| KA-02 | Essential | Run 1 `power`, PID `37668`, registered its executable and reason under `SYSTEM`. Host-owned `DISPLAY` entries were absent. | PASS |
| KA-03 | Essential | Run 1 stopped on Ctrl+C with `Stopped`, no failure and elapsed time `00:01:53.1255117`. The request was absent at 10:42:54 ART while PID `37668` was alive. The process exited at 10:43:08 ART with code `0`. | PASS |
| KA-04 | Essential | Run 2 `power --display`, PID `41408`, registered its executable and reason under both `SYSTEM` and `DISPLAY`. | PASS |
| KA-05 | Essential | Run 2 expired with `Stopped`, no failure and elapsed time `00:02:00.0004262`. Both requests were absent at 10:46:01 ART while PID `41408` was alive. The process exited at 10:46:16 ART with code `0`. | PASS |
| KA-06 | Essential | Run 3 `power --twice` used PID `36052` for both sessions, each with one listed host `SYSTEM` request. Both expired with `Stopped` and no failure. The request was absent at 10:52:24 and 10:54:38 ART with the PID alive. The process exited at 10:54:53 ART with code `0`. | PASS |
| KA-07 | Essential | During Run 1, the owner observed the idle pointer in the test window and reported no movement. | PASS |
| KA-08 | Essential | Runs 1–3 recorded the unelevated host token in physical session `1`. `powercfg` ran from the separate diagnostic console. | PASS |
| KA-09 | Additional, hardware and policy | Deferred to H03. Compare AC and battery under the same plan and record observed idle outcomes. The test system exposed S3. Modern Standby on battery may end system requests and requires suitable hardware. | NOT_EXECUTED |
| KA-10 | Additional, disruptive | Deferred to H03 with separate authorization per action. Lock, explicit Sleep, and shutdown may change or terminate registrations through Windows policy. Observe the actual behavior and post-action request state. | NOT_EXECUTED |

Capture `powercfg /requests` before, during, and after each applicable run. The host prints its PID. Attribute registrations using the executable and `MouJig Keep Awake session` reason correlated with the startup and cleanup times. A single listed request type does not expose the handle's internal reference count. Use the between-session and post-stop observations to detect retained registrations. Keep third-party requests in the baseline. Record prevention of idle sleep only if the idle timeout was observed under comparable conditions.

## Mouse Jiggler

| ID | Coverage | Scenario and required evidence | Status |
| --- | --- | --- | --- |
| MJ-01 | Essential | Run 4 started `MouseJiggler` at 10:55:54 ART in physical session `1`, with PID `8612` and an unelevated host token. | PASS |
| MJ-02 | Essential | Run 4 finished initial cursor positioning within the first second. The passive cursor samples showed no further displacement until 30.073 seconds after startup, consistent with the configured first 30-second interval. | PASS |
| MJ-03 | Essential | The final Run 5 repeat measured one physical pixel of horizontal displacement from `(-1427, 1103)` to `(-1426, 1103)` at 90.04 seconds. The owner confirmed that Notepad remained focused and the pointer was untouched after releasing the button. The nominal setting was 2 pixels. | PASS |
| MJ-04 | Essential | The owner typed at second 26 during a Run 5 repeat, and no displacement was sampled around second 30. In the final instrumented repeat, PID `38724`, the physical left button stayed down from second 39.81 to 76.38. The pointer stopped changing at second 40.74 and remained stationary through the 60-second interval. After release, it moved one physical pixel horizontally at second 90.04. | PASS |
| MJ-05 | Essential | Run 6 used the owner's monitor 2, with bounds `X [-1920, 0)` and `Y [795, 1875)`. The pointer stayed at `(-1905, 802)` across the 30-second interval and at `(-18, 807)` across the 60-second interval. The sampler detected no displacement or boundary crossing during either interval and reported zero read failures. PID `16104` stopped on Ctrl+C with `Stopped` and exit code `0`. | PASS |
| MJ-06 | Additional, hardware | Deferred to H03. Exercise seams, gaps, and topology changes across monitors. Display changes can invalidate the geometry sampled before an attempt. | NOT_EXECUTED |
| MJ-07 | Additional, hardware and settings | Deferred to H03. Compare physical travel with the nominal delta across DPI scales and pointer settings. Windows can scale or clip relative input differently across configurations. | NOT_EXECUTED |
| MJ-08 | Essential | Run 4 stopped on Ctrl+C with `Stopped`, no failure and elapsed time `00:01:45.9769745`. PID `8612` exited with code `0` at 10:57:40 ART. The immediate sample included larger pointer changes. A separate passive observation after exit recorded 52 seconds without position changes. | PASS |
| MJ-09 | Essential | Run 5 expired with `Stopped`, no failure, and elapsed time `00:02:00.0036919`. PID `37876` exited at 12:36:45 ART with code `0`. Passive sampling recorded no position change after the final snapshot through the 32-second post-exit window, with zero cursor read failures. | PASS |
| MJ-10 | Essential | Run 4 had 54 successful request samples before startup, during the session, and after exit. None listed a host-owned power request. | PASS |

Use passive observation such as an external camera or a capture with the pointer included. When input or focus is needed to start or stop the run, mark it on the timeline. An interval with no visible motion is an observation. The observer may be unable to tell whether a safety check skipped the attempt or Windows accepted movement without measurable displacement. Native probes are non-atomic and the edge margin is heuristic. The [Windows API decision](../adr/ADR-004-native-windows-integration.md#mouse-jiggler-decision) documents how console attachment, desktop, activity, and geometry affect eligibility.

## Recording a run

- Record the scenario ID, tested commit, Windows build, SDK, device class, power source, physical console and token context, monitor layout, DPI and pointer settings as applicable.
- Record the exact command, timestamps, final snapshot, any cleanup error, exit code, and relevant diagnostic or visual evidence. Redact unrelated process names or identifiers before sharing logs.
- Use `PASS` when observations meet the scenario criteria, `FAIL` when behavior contradicts them, `BLOCKED` when a required prerequisite prevents observation, `NOT_EXECUTED` for an additional case awaiting scheduling or availability checks, and `NOT_APPLICABLE` only with a recorded reason.
- For a failure, record steps, affected requirement, expected and observed results, severity, and evidence. Track explicit Sleep, lock, or shutdown separately from idle prevention, and distinguish observed input from inferred engine operations.
- Consider `READY_FOR_OWNER_DESKTOP_INTEGRATION_REVIEW` once the essential scenarios of both engines pass and any remaining additional cases and risks are documented.
