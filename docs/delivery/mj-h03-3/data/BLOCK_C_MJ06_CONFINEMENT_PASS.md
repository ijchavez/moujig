# MJ-06 cursor confinement closure

**December 8, 2026 · `MJ06_CURSOR_CONFINEMENT_OWNER_REVIEW_PASS`.** The owner accepted the functional `PASS` recorded at `0f15b5727dba6abd842d142d8e0081178e4e6b48`, with 183 tests passed in each CI run. A single separately authorized activation with the updated operator panel met all confinement criteria. The initial run and the first repeat retain their historical `INCONCLUSIVE` results. [Hardware matrix](../../../testing/H03_NATIVE_HARDWARE_MATRIX.md) · [Initial run](BLOCK_C_MJ06_CONFINEMENT_EVIDENCE.md) · [First repeat](BLOCK_C_MJ06_CONFINEMENT_REPEAT_EVIDENCE.md) · [Push CI](https://github.com/ijchavez/moujig/actions/runs/48143909381) · [Pull request CI](https://github.com/ijchavez/moujig/actions/runs/48143920996)

## Stopped preflight

The verified isolated Release from `178ae4428d2c3b97acd8d1e16073bcda7491a80e` ran as a standard user in physical console session 5. All 11 files matched the baseline manifest. The original `GetClipCursor` rectangle covered the full virtual desktop. In Stopped, the observer verified the temporary rectangle and restored the original bounds after Escape, focus loss, close, deliberate error and local timeout. The timeout released the clip in 1.403 s while the fixture UI thread was paused. A separate local watchdog held an independent fallback deadline. The operator pressed Escape in the live fixture and the original bounds were read back before the Start cue. [Release hashes](block-c-mj06-confinement-pass/release-sha256.txt) · [Preflight trace](block-c-mj06-confinement-pass/verification.json)

The updated panel displayed the count of verified narrow and recovery pulses while the operator kept the pointer and keyboard idle. The operator used manual Start at a 30-second interval and nominal 2 px.

## Motion and release

| Scenario | Evidence |
| --- | --- |
| A · Wide clip | `GetClipCursor` confirmed `[1329, 1036, 1490, 1177)`. The first pulse produced one injected move and +1 px of physical horizontal travel from `(1409, 1106)` to `(1410, 1106)` on the primary monitor, with zero Y movement. The application lasted 28.933 s. |
| B · Narrow clip | The 15 px-wide rectangle was `[1403, 1098, 1418, 1115)`. From `(1410, 1106)`, the preventive 16 px probes gave X = 1394 and 1426, both outside the rectangle. Two consecutive eligible pulse windows had 75 and 73 valid samples, with stable position and input tick. The low-level hook recorded zero injected moves throughout the 61.964 s narrow application. |
| C · Release | The fixture released the clip after the second suppressed window. `GetClipCursor` matched the original bounds. The next two pulses produced −1 px and +1 px of physical horizontal travel and one injected move each, 30.003 s apart. The event trace showed no additional injected movement from release through the post-Stop observation. |

The low-level mouse hook provides the injected flag and physical event coordinates. Attribution uses pulse timing, focus, idle state, the unchanged manual-input count and matching physical movement. The two narrow windows were anchored to the wide-clip pulse and bracketed by positive motion observations in the same activation. [Sample windows](block-c-mj06-confinement-pass/pulse-samples.csv) · [Injected motion](block-c-mj06-confinement-pass/injected-motion.csv)

## Closure

The owner made one manual Start, then manually stopped and exited MouJig. The conservative active duration was 163.770 s in a 208.747 s campaign. In Stopped, 649 stationary samples spanned 31.017 s with zero mouse events in that window. Manual Exit returned code 0. An independent postflight read confirmed the original clip bounds, monitor rectangles and resolutions, effective DPI, and pointer speed and acceleration policy. The watchdog finished without emergency dispatch. No MouJig process remained. [Lifecycle and snapshots](block-c-mj06-confinement-pass/verification.json)
