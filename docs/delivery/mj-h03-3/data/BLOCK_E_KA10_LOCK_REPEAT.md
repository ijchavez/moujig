# KA-10 Lock repeat

**December 9, 2026 · `PASS` · `KA10_LOCK_READY_FOR_OWNER_REVIEW` at delivery.** The owner separately authorized one repeat after the observer correction. The historical first attempt remains `INCONCLUSIVE` before Start. This run covers one manual Lock and Unlock of the same physical Windows console session with Keep Awake active and display retention off. [First attempt](BLOCK_E_KA10_LOCK_ATTEMPT.md) · [Authorized procedure](BLOCK_E_KA10_LOCK_PLAN.md)

**Owner acceptance · `KA10_LOCK_OWNER_REVIEW_PASS`.** On December 9, 2026, the owner approved `290a29cb6f79e9db7b17616da6c7676eecb747b2` after independently verifying the original traces, all 39 complete queries during Lock, all 42 post-Stop queries and both CI runs with 183 tests passed each. This closes KA-10 Lock for the observed scope. [Original traces and verification](block-e-ka10-lock-repeat/verification.json)

## Same-session transition

Before launch, the standard-user observer registered WTS in session 8, matched all 11 Release hashes and confirmed an available independent watchdog and a complete, clear read from the elevated diagnostic reader. After launch the observers verified the isolated path, PID 49112, creation time and console session. The corrected window lookup verified the process-owned controls and that **Keep display on** was off before Start. [Preflight](block-e-ka10-lock-repeat/preflight.json) · [Release hashes](block-e-ka10-lock-repeat/release-sha256.txt) · [Lifecycle trace](block-e-ka10-lock-repeat/session.jsonl)

| Phase | Observed result |
| --- | --- |
| Before Lock | One manual Start. The same PID reported Running. An exact-path `powercfg /requests` read found the isolated executable's SYSTEM request with the expected reason and no DISPLAY request before the Lock cue. |
| While locked | WTS recorded Lock and Unlock for session 8, 28.662 s apart by the monotonic clock. All 39 queries completed entirely within that interval found own SYSTEM and zero own DISPLAY. The evidence covers the completed queries. |
| After Unlock | The same PID reported Running in a UI read completed 3.634 ms after the notification. The first complete power read begun afterward again showed own SYSTEM and zero own DISPLAY. It completed 0.330 s after Unlock. Both reads preceded the manual Stop cue. |
| After Stop | Manual Stop completed within 39.154 s of the conservative Start bound. The same live process stayed Stopped for 30.705 s, with 227 lifecycle samples and 42 complete zero-own-request reads in the observation. |
| Exit and postflight | Manual Exit returned code 0. The watchdog recorded no forced exit. A complete query begun after Exit found zero own requests. The Release, watchdog and reader had all exited. The original power scheme, AC/DC timeouts, plan fingerprint, preferences and startup registration matched the preflight. The reader closed 108.808 s after the launch record. |

The operator controlled Start, Lock, Unlock, Stop and Exit. The observation used WTS notifications, process and UI state, and read-only power queries. The traces contain those measurements without credentials or lock-screen content. The result covers Lock in the observed session and power policy. [Power queries](block-e-ka10-lock-repeat/power.jsonl) · [Watchdog trace](block-e-ka10-lock-repeat/watchdog.jsonl) · [Postflight](block-e-ka10-lock-repeat/postflight.json)

To verify timings, use the `launchTick` and `ticksPerSecond` in the verification record. Compare the `Tick` values inside the two WTS events. Join the post-Unlock and Stopped markers to `startTick` and `endTick` in the power trace. Use the watchdog and controller exit records to corroborate PID and code, then compare the original and final configuration in postflight. [Verification record](block-e-ka10-lock-repeat/verification.json)
