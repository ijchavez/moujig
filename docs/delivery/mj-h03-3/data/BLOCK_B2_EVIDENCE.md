# MJ-H03.3 Block B.2 — Keep Awake functional isolation

**PASS**, December 4, 2026. The isolated production Release acquired SYSTEM and released it after the owner's ordinary Stop. The same PID remained alive and Stopped for 31.548 seconds. The owner then used Exit and the process returned code 0. This is functional evidence for one activation. The PERF-06 profile window and the historical release and cleanup failures are tracked in the original records. [Block B evidence](BLOCK_B_EVIDENCE.md) · [Block B.1 evidence](BLOCK_B1_EVIDENCE.md)

The review baseline was `caa3b96b34eb055336bc6a46c0b339857a5fd824`. The isolated Release came from `178ae4428d2c3b97acd8d1e16073bcda7491a80e`. All 11 staged file hashes matched the verified Release. MouJig ran under a standard token with a fresh process-scoped LocalAppData. The initial UI observation confirmed Keep display on was off. The owner manually authorized UAC for the independent `powercfg /requests` reader, PID 9488. The first read and the baseline before Start showed zero own requests. [Release hashes](block-b2/release-sha256.txt) · [Process identity](block-b2/identity.json) · [Initial power read](block-b2/power-ready.json)

The owner minimized MouJig to the tray and confirmed selecting **Start session** from the real Explorer notification-area menu and issuing **Stop** and **Exit** manually. The passive state observer recorded PID 25624 in Windows session 4. The main window stayed hidden from just before Start through the post-Stop observation. The operator cues used a non-topmost status window with no sounds. The independent watchdog made no emergency dispatches. The test used one activation and lasted 71.623 seconds in total, including 5.493 seconds of conservative active time. [Cues](block-b2/cues.jsonl) · [Start bound](block-b2/start.json) · [State trace](block-b2/session.jsonl) · [Observer source hashes](block-b2/observer-sha256.txt)

The Running observation and complete overlapping reads showed SYSTEM with the expected MouJig reason. DISPLAY was absent in all recorded reads. The first complete query begun after confirmed Stopped started at +0.656 seconds and found zero own requests. During the 31.548-second observation, all 42 power reads showed zero own requests. All 493 state samples showed Stopped, with Start available and the mode and display controls enabled. The largest gap in the state observation was 0.079 seconds.

| Requested checkpoint after Stop | Query start after Stop | Own SYSTEM | Own DISPLAY |
| ---: | ---: | ---: | ---: |
| 2 s | 2.134 s | 0 | 0 |
| 5 s | 5.094 s | 0 | 0 |
| 10 s | 10.248 s | 0 | 0 |
| 30 s | 30.162 s | 0 | 0 |

The Exit cue followed the observation window. The first read initiated after the clean process exit also found zero own requests. Final inspection found zero scoped MouJig, diagnostic reader or observer processes and no pending UAC. [Stop signal](block-b2/stopped.json) · [Power trace](block-b2/power.jsonl) · [Exit signal](block-b2/exited.json) · [Verification summary](block-b2/verification.json)
