# MJ-06 cursor confinement repeat

**December 8, 2026 · `INCONCLUSIVE`.** One separately authorized activation repeated MJ-06 at a 30-second interval and nominal 2 px. The wide clip and the first eligible narrow slot were verified. A left-button click after that slot triggered immediate release and a manual Stop cue. The second narrow slot and motion at the normal cadence after release remain pending in the same-run procedure. [Verification record](block-c-mj06-confinement-repeat/verification.json) · [Initial run](BLOCK_C_MJ06_CONFINEMENT_EVIDENCE.md) · [Hardware matrix](../../../testing/H03_NATIVE_HARDWARE_MATRIX.md)

## Stopped preflight

The isolated verified Release ran as a standard user in physical console session 5. Its 11 files matched the SHA-256 manifest from baseline `178ae4428d2c3b97acd8d1e16073bcda7491a80e`. `GetClipCursor` returned the full virtual desktop before the fixture applied a clip. In Stopped, the fixture read back the temporary bounds and restored the original bounds after Escape, focus loss, close, a deliberate error and local timeout. The timeout thread released the clip after 1.427 s while the UI thread was paused. The separate local watchdog validated the original bounds and held the independent fallback deadline. The operator pressed Escape in the live fixture, and the bounds were verified before the Start cue. [Release manifest](block-c-mj06-confinement-repeat/release-sha256.txt)

The corrected observer serialized the two 16 px probes successfully for each of the 15 X coordinates of the narrow clip in a local check before the run. The live capture also serialized both probe values for the first narrow slot.

## Observations

| Scenario | Observed result |
| --- | --- |
| A · Wide clip | `GetClipCursor` confirmed `[1252, 1007, 1413, 1148)`. The first scheduled pulse produced one injected movement and physical travel from `(1332, 1077)` to `(1333, 1077)` on the primary monitor, after 27.875 s idle. The clip lasted 27.937 s. |
| B · Narrow clip | `GetClipCursor` confirmed `[1326, 1069, 1341, 1086)`. At `(1333, 1077)` both 16 px probes, X = 1317 and 1349, were outside the clip. The first eligible slot had 74 verified samples over 3.447 s, beginning at 28.500 s idle. The physical point and last input tick stayed fixed, and the mouse hook recorded zero injected moves or write errors. |
| C · Release | After the first narrow slot, the hook recorded left-button down and up with flags `0`. The observer released the clip on the button-down input. The first restored sample was 82.1 ms after button-down and 34.524 s after the recorded narrow application. The owner stopped before a post-release movement slot. Original bounds were confirmed. |

The hook supplies an injected flag and coordinates. Attribution uses the pulse timing, focus, input idle state, unchanged manual-input count and matching physical movement. The click that ended the run occurred after the first narrow observation window. [Sample windows](block-c-mj06-confinement-repeat/pulse-samples.csv) · [Injected movement](block-c-mj06-confinement-repeat/injected-motion.csv) · [Click and restoration data](block-c-mj06-confinement-repeat/verification.json)

## Closure

The operator started and stopped manually. The conservative active duration was 67.289 s in a 133.440 s campaign. After Stop, 644 stationary samples spanned 31.011 s in Stopped, with zero mouse events in that window. Manual Exit returned code 0. Postflight `GetClipCursor`, monitor rectangles and resolutions, effective DPI, and pointer speed and acceleration matched the baseline. The watchdog completed without emergency dispatch. No MouJig process remained. [Lifecycle and snapshots](block-c-mj06-confinement-repeat/verification.json)
