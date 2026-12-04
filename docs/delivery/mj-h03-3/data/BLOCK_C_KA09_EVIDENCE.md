# MJ-H03.3 Block C — KA-09 AC and battery

**INCONCLUSIVE** overall on December 4, 2026. The AC run passed. The battery run demonstrated SYSTEM acquisition and post-exit absence of own requests. Its coordinated Stop and Exit left the independent manual Stop and same-live-PID release checks unverified. The owner authorized one activation per source. Both were consumed. [Verification summary](block-c-ka09/verification.json)

The Release came from `178ae4428d2c3b97acd8d1e16073bcda7491a80e`. All 11 hashes matched the staged B.2 Release. Both launches used a fresh process-scoped profile, a standard token on physical Windows session 4, Keep Awake selected and Keep display on off. The adapted B.2 observers read session state and exact-path SYSTEM and DISPLAY. The separate elevated reader was used exclusively for `powercfg /requests`. The owner operated the session controls and the charger. [Release hashes](block-c-ka09/release-sha256.txt) · [Observer hashes](block-c-ka09/observer-sha256.txt)

| Source | Result | Conservative active time | Observations |
| --- | --- | ---: | --- |
| AC, 79% charge, PID 4268 | PASS | 15.899 s | The initial query was clear. Running acquired SYSTEM with the expected reason, with DISPLAY absent. Manual Stop left the same PID live and Stopped for 31.525 s. All 487 state samples showed Stopped and 41 complete requests queries showed zero own requests. The owner confirmed manual Exit and the process returned 0. |
| Battery, 79% charge, PID 23188 | INCONCLUSIVE | 13.588 s | Windows reported battery power before launch, and the last query before launch had zero own requests. The owner started before the Start cue. Running acquired SYSTEM with the expected reason, with DISPLAY absent. The owner closed with X and confirmed Stop and Exit. The observer saw Stopping by 13.440 s and process exit code 0. No Stopped sample was recorded while the PID was live. The first post-exit query showed zero own requests. |

## AC close review

The initial observer ended its 22-second Exit wait just before the owner closed the window. The passive state watcher independently recorded the normal exit. The owner's confirmation and the raw trace resolve that local observer timeout. The first reopened reader returned zero own requests 64.840 s after exit while AC was still connected. A first resumption held the battery trial while reviewing an unset summary count. The later resumption independently recomputed the 487 Stopped samples from the raw trace, read zero own requests again, and then cued the owner to unplug. The original clock and the original AC active charge applied throughout. [AC state trace](block-c-ka09/ac/session.jsonl) · [AC power trace](block-c-ka09/ac/power.jsonl) · [Initial observer result](block-c-ka09/ac/campaign.json) · [First post-exit read](block-c-ka09/reader-reopen/power-ready.json) · [AC review](block-c-ka09/battery/ac-reviewed.json)

## Battery and restoration

For battery, the lower bound starts at process launch because the first state sample already showed Running. The early Start triggered the observer's cleanup cue. The owner used coordinated close, which accounts for the observed Stopping and normal Exit. The separate Stop and post-Stop observation remain outstanding for this source. [Battery state trace](block-c-ka09/battery/session.jsonl) · [Battery power trace](block-c-ka09/battery/power.jsonl) · [Power-source and operator cues](block-c-ka09/battery/events.jsonl)

The campaign lasted 262.359 s, with 29.488 s of combined conservative active time. Windows reported AC → battery → AC. The active Balanced plan and all four timer values matched at closeout. AC/DC sleep values were 0/600 s and AC/DC display values were 0/180 s. The final query found zero own requests. Both test processes exited normally, the diagnostic reader ended, and there was no forced termination. Effective automatic S3 sleep prevention remains KA-IDLE. [Ending snapshots and original deadline](block-c-ka09/battery/campaign.json)
