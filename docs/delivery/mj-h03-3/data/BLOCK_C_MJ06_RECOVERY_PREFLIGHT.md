# MJ-06 existing topology recovery preflight

This record describes the preparation before the owner joined the physical run. [Completed recovery](BLOCK_C_MJ06_RECOVERY_EVIDENCE.md)

The owner accepted the technical review of `0c1cedfa9ae85ff427a2db4e63715d4ad7226c9d` and authorized one additional Mouse Jiggler activation for the five pending MJ-06 points. The accepted results remain MJ-06 `INCONCLUSIVE` with partial coverage, MJ-07 `PASS` for the evaluated configuration, REV-24 `OWNER PASS`, KA-09 `PASS`, and KA-IDLE `DEFERRED`. [Prior physical evidence](BLOCK_C_PHYSICAL_EVIDENCE.md)

The read-only check at 16:04 UTC on December 8, 2026 found the same three displays and their original physical rectangles, DPI and pointer policy. All 11 files of the isolated Release from `178ae4428d2c3b97acd8d1e16073bcda7491a80e` matched the verified hashes. The geometry check confirmed the proposed references, including the exposed right edge of the upper-left display next to the gap at negative Y. [Previously verified Release hashes](block-c-physical-run/release-sha256.txt)

| Pending point | Reference | Inclusive physical region used by the observer |
| --- | --- | --- |
| Primary interior | `(1280, 800)` | X `1130` to `1430`, Y `675` to `925` |
| Primary right edge | `(2559, 800)` | X `2559`, Y `675` to `925` |
| Shared vertical seam | `(0, 400)` | X `−8` to `8`, Y `310` to `490` |
| Shared horizontal seam | `(−960, 795)` | X `−1080` to `−840`, Y `790` to `800` |
| Upper-left edge beside the gap | `(−1, −140)` | X `−1`, Y `−215` to `−65` |

The observer checks for live nonzero window and control handles and a Stopped sample with working cursor and mouse-event reads before the Start cue. Planned point advancement uses a verified region, the required input idle time, and a clean sampling window around an eligible pulse. Manual positioning keeps the point pending. The classifier passed five in-memory checks covering inward motion, a boundary crossing, a zero-displacement injected event, a silent window, and manual contamination. The local cue reserves time for manual Stop, the full 30-second post-Stop observation, and manual Exit.

The owner must be at the physical console for Start and repositioning. Preparation completed with zero activations, and the 12-minute campaign clock has not started. Each of the five points remains pending physical measurement. Confinement and topology transitions remain separately scoped.
