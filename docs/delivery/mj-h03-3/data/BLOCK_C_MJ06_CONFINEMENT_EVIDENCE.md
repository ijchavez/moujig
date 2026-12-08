# MJ-06 cursor confinement evidence

**December 8, 2026 · historical `INCONCLUSIVE`.** The single authorized activation demonstrated horizontal movement inside the wide clip and supplied evidence of one eligible narrow slot with zero injected mouse movement events. The observer failed while recording that slot and released the clip before the second narrow slot and post-release recovery. The later closure campaign met those criteria. [Closure evidence](BLOCK_C_MJ06_CONFINEMENT_PASS.md) · [Verification record](block-c-mj06-confinement/verification.json)

## Stopped preflight

The standard-user observer and the isolated Release ran in physical console session 5. All 11 Release hashes matched baseline `178ae4428d2c3b97acd8d1e16073bcda7491a80e`. `GetClipCursor` returned the full virtual desktop `[-1920, -285, 2560, 1875)` before confinement. The Release reported Stopped with Mouse Jiggler selected, 30 seconds and nominal 2 px. [Release hashes](block-c-mj06-confinement/release-sha256.txt)

`MouseJigglerStrategy` probes each horizontal direction at eight times the nominal move. A probe must fit the right-exclusive clip and remain on the source monitor. `ConfinedCursorUsesOnlyAFittingDirection` covers suppression when neither direction fits and selection of the alternate direction when it fits. [Strategy](../../../../src/MouJig.Infrastructure.Windows/MouseJigglerStrategy.cs) · [Unit test](../../../../tests/MouJig.UnitTests/MouseJigglerStrategyTests.cs)

The fixture applied and read back a temporary rectangle. In Stopped it verified release through Escape delivered to the fixture window, actual loss of focus to a second window, window close, a deliberate exception and local timeout. The timeout thread released the clip in 1.418 s while the fixture UI thread was paused. The original bounds matched after each case. A separate local watchdog verified the initial and final bounds and held a fallback deadline. The operator then pressed Escape in the live fixture and confirmed the original bounds before the Start cue. An earlier observer startup aborted while resolving the Stopped window handles, before issuing a Start cue or applying a clip. The watchdog removed that isolated process.

## Observations

| Scenario | Observed result |
| --- | --- |
| A · Wide clip | `GetClipCursor` confirmed `[1393, 1024, 1554, 1165)`. At the second scheduled pulse after Start, one injected mouse move coincided with physical travel from `(1473, 1094)` to `(1474, 1094)` inside the clip and primary monitor. The input was idle for 39.844 s before the event. The wide clip lasted 39.917 s. |
| B · Narrow clip | `GetClipCursor` confirmed `[1466, 1086, 1483, 1103)`. From `(1474, 1094)`, the 16 px probes reached X = 1458 and 1490, both outside the clip. The first predicted pulse after A had 71 valid, focused samples spanning 3.459 s, beginning after 28.532 s of input idle. The low-level mouse hook recorded zero injected moves in that window, with stable physical position, unchanged last input and zero hook write errors. The first restored sample arrived 32.003 s after the recorded application. |
| C · Release | The observer released the clip on error and the next read matched the original limits. Manual Stop followed before a post-release pulse could establish recovery or cadence. |

The hook captures the Windows injected flag and physical event coordinates. The flag carries no process identity. Attribution uses the timing, focus, idle state, unchanged manual-input count and the matching physical delta. Inside the narrow window the event trace and the clip geometry jointly support one suppressed pulse. [Sample windows](block-c-mj06-confinement/pulse-samples.csv) · [Injected motion](block-c-mj06-confinement/injected-motion.csv)

The local PowerShell observer failed while serializing the narrow slot because the array expression bound part of the coordinate arithmetic to an array. The capture preserved the underlying samples and hook counters. The local fixture now groups each offset expression explicitly and uses a 15 px-wide narrow clip so both 16 px probes fall outside it from every included X. This repair was checked offline. The running Release had no confirmed production defect.

## Closure

The operator manually started once and manually stopped the same process. The conservative active duration was 95.580 s in a 165.870 s campaign. After Stop, 645 stationary samples spanned 31.018 s in Stopped, with zero mouse events in that window. Manual Exit returned 0. Postflight `GetClipCursor`, the three monitor rectangles and resolutions, their effective DPI, and the speed and acceleration settings matched the baseline. The local watchdog finished without emergency dispatch during the activation campaign. No MouJig process remained. [Closure record](block-c-mj06-confinement/verification.json)
