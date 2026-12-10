# MJ-H03.3 Block C physical Mouse Jiggler evidence

On December 8, 2026, the owner authorized one Mouse Jiggler activation for MJ-06, MJ-07 and REV-24 on the existing desktop. The campaign took **630.555 s**, with **373.323 s** conservatively charged from the last verified Stopped sample before Start through confirmed Stopped. The test used the existing x64 Release from `178ae4428d2c3b97acd8d1e16073bcda7491a80e`. All 11 file hashes matched. MouJig ran in the physical console session as a standard user with a fresh process-scoped profile, the default 30 s interval and nominal 2 px displacement. [Verification and event timestamps](block-c-physical-run/verification.json) · [Release hashes](block-c-physical-run/release-sha256.txt)

The first observer accepted a zero window handle before the main window was available. The owner confirmed Stopped and closed that process normally. The corrected observer verified the second process in Stopped before giving the Start cue, using the original campaign clock. Only that process ran a session. The owner used a harmless foreground panel with physical coordinates and manual Stop and Exit cues. [Physical coordinate excerpts](block-c-physical-run/physical-samples.csv)

| Display | Physical top-left | Resolution | Effective DPI |
| --- | --- | --- | --- |
| Primary | `(0, 0)` | `2560 × 1600` | `120 × 120` |
| Upper left | `(−1920, −285)` | `1920 × 1080` | `96 × 96` |
| Lower left | `(−1920, 795)` | `1920 × 1080` | `96 × 96` |

The Windows mouse settings returned speed `10`, acceleration `1`, and thresholds `6` and `10`. The physical rectangles, effective DPI, pointer settings and full virtual-desktop clip bounds matched before and after. The owner operated all session commands. The observer sampled `GetPhysicalCursorPos`, tagged mouse events with the Windows low-level injected flag, and passed every event through. Attribution used scheduled timing, paired physical samples, foreground state, and the absence of manual mouse events in the sample bracket. The injected flag supplies event type information and has no source PID. [Before and after snapshots and injection brackets](block-c-physical-run/verification.json)

| Seconds after conservative Start | Display and location | Physical before → after | Signed physical delta |
| --- | --- | --- | --- |
| 60.126 | Lower-left interior, 96 DPI | `(−1304, 1155)` → `(−1302, 1155)` | `+2, 0` |
| 120.152 | Upper-left interior, 96 DPI | `(−963, 479)` → `(−963, 479)` | `0, 0` |
| 180.177 | Lower-left interior, 96 DPI | `(−963, 1335)` → `(−963, 1335)` | `0, 0` |
| 240.195 | Primary upper-right corner, 120 DPI | `(2559, 0)` → `(2558, 0)` | `−1, 0` |
| 330.247 | Upper-left interior, 96 DPI | `(−987, 254)` → `(−986, 254)` | `+1, 0` |

**MJ-06 · INCONCLUSIVE for existing-topology coverage.** Physical horizontal travel stayed on the same monitor in both negative-coordinate interiors and moved inward at the primary upper-right corner. The primary interior, the outer edge away from the corner, the vertical and horizontal shared seams, and the exposed edge adjacent to the gap lacked a qualifying observation. The pointer was still being positioned or short of the target at the planned slots. The owner reported that the guidance changed too quickly for precise placement. Confinement and topology transitions were outside this authorization.

**MJ-07 · PASS for the existing DPI and pointer policy.** Four injected events at 96 DPI yielded `+2`, `0`, `0` and `+1` physical px. One at 120 DPI yielded `−1` physical px. The vertical delta was zero in every bracket. The two zero-delta events showed no measured physical travel. At 120 DPI, the sample was at the corner. Location and direction differed across the observations, so the results do not isolate the effect of DPI. Changed DPI and pointer policies were outside this authorization.

**REV-24 · OWNER PASS.** The owner confirmed choosing **Start session** from MouJig's real notification-area menu. The trace records a manual right click with Explorer foreground, then a manual selection while a popup owned by the scoped MouJig PID had foreground and the main window remained hidden. The first attributable physical movement occurred about 60.126 s after the conservative Start time in the lower-left interior. The owner manually chose **Stop session**. The same live PID stayed in Stopped for 397 consecutive physical samples spanning **30.993 s**, with no mouse events, held buttons or coordinate changes during that interval. After the Exit cue, the owner selected **Exit** and the process returned code 0. [Command and closeout evidence](block-c-physical-run/verification.json)
