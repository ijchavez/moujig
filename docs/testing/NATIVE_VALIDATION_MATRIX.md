# MJ-H01.4 native validation matrix

**Status** `NATIVE_VALIDATION_BLOCKED` on 2026-12-01. The owner authorized the six essential runs. The verified x64 host is available and its product tree matches main baseline `e291baf57b4f93575f292142aae872f7073a434d`. The shell's Windows session matched the physical console session, while its input and output were redirected. `powercfg /a` succeeded and listed S3 and hibernation. `powercfg /requests` returned exit code `1` with an insufficient-permissions message. The controlled test window, interactive host console, and separate diagnostic console with read access remain to be confirmed. [Baseline Windows CI](https://github.com/ijchavez/moujig/actions/runs/46538095945) · [Delivery report](../delivery/mj-h01-4/DELIVERY_REPORT.md)

Use the [essential runs for owner authorization](TEST_STRATEGY.md#essential-runs-for-owner-authorization) for the exact commands, maximum duration, effects, and cancellation steps. The automated suite and the host build provide managed evidence. All matrix statuses below refer to observations from the real Windows adapters.

## Keep Awake

| ID | Coverage | Scenario and required evidence | Status |
| --- | --- | --- | --- |
| KA-01 | Essential | Capture `powercfg /a` and `powercfg /requests` before startup on the test machine. `powercfg /a` succeeded during preflight. The request listing was denied, so the baseline of existing entries is missing. | BLOCKED |
| KA-02 | Essential | Start `power`. Record `SYSTEM` for the host executable and reason, and check for absence of a host-owned `DISPLAY` request. | BLOCKED |
| KA-03 | Essential | Press Ctrl+C during `power`. Record clean `Stopped` and check release while the host PID is still alive. | BLOCKED |
| KA-04 | Essential | Start `power --display`. Record host-owned `SYSTEM` and `DISPLAY` requests. | BLOCKED |
| KA-05 | Essential | Let `power --display` expire. Check that both host entries disappear during the post-stop observation window. Record `Stopped`, elapsed time, and exit status. | BLOCKED |
| KA-06 | Essential | Run `power --twice` to reuse the engine in a single process. Capture matching request counts during the two sessions and absence in the interval between them and after the second one. | BLOCKED |
| KA-07 | Essential | Observe the idle pointer during Keep Awake. Record any motion and distinguish human or other application activity where observable. | BLOCKED |
| KA-08 | Essential | Execute all essential Keep Awake cases under a standard account with an unelevated host. Record account and token context without personal identifiers. If necessary, run `powercfg` from a separate diagnostic console. | BLOCKED |
| KA-09 | Additional, hardware and policy | With the same plan and equivalent runs, compare AC and battery. Record available sleep states, idle timeout, registrations, and whether sleep or display timeout actually occurred. Record the observation window and any Modern Standby limitations. | NOT_EXECUTED |
| KA-10 | Additional, disruptive | Observe lock, explicit Sleep, and shutdown separately and only after authorization for each action. Record existing policies, observed Windows behavior and changes to the host requests where measurable. | NOT_EXECUTED |

Capture `powercfg /requests` before, during, and after each applicable run. The host prints its PID. Attribute registrations using the executable and `MouJig Keep Awake session` reason correlated with the startup and cleanup times. A single listed request type does not expose the handle's internal reference count. Use the between-session and post-stop observations to detect retained registrations. Keep third-party requests in the baseline. Record prevention of idle sleep only if the idle timeout was observed under comparable conditions.

## Mouse Jiggler

| ID | Coverage | Scenario and required evidence | Status |
| --- | --- | --- | --- |
| MJ-01 | Essential | Start `mouse` from an unelevated console and record selection, PID, and successful startup. | BLOCKED |
| MJ-02 | Essential | Observe from startup through the first eligible interval. Record timestamps, the 30-second setting, when the pointer became idle, and any movement before and after the interval. | BLOCKED |
| MJ-03 | Essential | Observe at least one real horizontal displacement with the test window focused. Record starting and ending coordinates or equivalent visual measurements, including units and capture method. | BLOCKED |
| MJ-04 | Essential | In the test window, use ordinary pointer or keyboard input near an interval, then try benign drag or capture. Record observed suppression, resumption when idle, and any interference. | BLOCKED |
| MJ-05 | Essential | Observe both horizontal edges on one monitor. Record approach position, visible movement or skip, and whether motion stayed within the intended bounds. | BLOCKED |
| MJ-06 | Additional, hardware | Repeat near seams, gaps, and negative origins where the monitor layout supports them. Record each monitor's geometry and any topology changes. | NOT_EXECUTED |
| MJ-07 | Additional, hardware and settings | Compare actual travel with the nominal 2-pixel delta at the available DPI scales and pointer settings. Record the settings and any skips or clipped motion. | NOT_EXECUTED |
| MJ-08 | Essential | Press Ctrl+C after an eligible attempt and record the last motion, cleanup time, and exit status. Watch for at least one further 30-second interval. Record near-stop motion separately because Windows may deliver a previously accepted event. | BLOCKED |
| MJ-09 | Essential | Let a separate run expire. Record the final snapshot and exit status, then observe the unchanged test window for at least one further interval. Record motion and its timing if visible. | BLOCKED |
| MJ-10 | Essential | Compare `powercfg /requests` before, during, and after `mouse`. Record any change attributable to the host. | BLOCKED |

Use passive observation such as an external camera or a capture with the pointer included. When input or focus is needed to start or stop the run, mark it on the timeline. An interval with no visible motion is an observation. The observer may be unable to tell whether a safety check skipped the attempt or Windows accepted movement without measurable displacement. Native probes are non-atomic and the edge margin is heuristic. The [Windows API decision](../adr/ADR-004-native-windows-integration.md#mouse-jiggler-decision) documents how console attachment, desktop, activity, and geometry affect eligibility.

## Recording a run

- Record the scenario ID, tested commit, Windows build, SDK, device class, power source, physical console and token context, monitor layout, DPI and pointer settings as applicable.
- Record the exact command, timestamps, final snapshot, any cleanup error, exit code, and relevant diagnostic or visual evidence. Redact unrelated process names or identifiers before sharing logs.
- Use `PASS` when observations meet the scenario criteria, `FAIL` when behavior contradicts them, `BLOCKED` when a required prerequisite prevents observation, `NOT_EXECUTED` for an additional case awaiting scheduling or availability checks, and `NOT_APPLICABLE` only with a recorded reason.
- For a failure, record steps, affected requirement, expected and observed results, severity, and evidence. Track explicit Sleep, lock, or shutdown separately from idle prevention, and distinguish observed input from inferred engine operations.
- Consider `READY_FOR_OWNER_DESKTOP_INTEGRATION_REVIEW` once the essential scenarios of both engines pass and any remaining additional cases and risks are documented.
