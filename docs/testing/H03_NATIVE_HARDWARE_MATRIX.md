# MJ-H03.3 native Windows and hardware matrix

The authorized production baseline is `178ae4428d2c3b97acd8d1e16073bcda7491a80e`, the merge of PR #13. Block A records readiness on the Windows host. Block B records 12 production process starts and six trials with both valid sampling and confirmed normal cleanup. Earlier native, desktop, and managed profiling results retain their original status. [Delivery report](../delivery/mj-h03-3/DELIVERY_REPORT.md) · [Execution protocol](H03_NATIVE_EXECUTION_PROTOCOL.md) · [Block B evidence](../delivery/mj-h03-3/data/BLOCK_B_EVIDENCE.md)

Use `PASS` for direct evidence meeting the scenario criteria, `OWNER PASS` when an identified owner observation supplies the required evidence, `FAIL` for a verified deviation, `BLOCKED` for an unavailable prerequisite, `NOT_EXECUTED` for a planned run awaiting authorization or scheduling, `NOT_APPLICABLE` for an unsupported case on the tested host, and `INCONCLUSIVE` when an executed run cannot distinguish the expected behavior from other explanations.

Block B.1 reproduced the historical instrument's stale-toggle path in a disposable fixture. The queued click admitted a new fixture session after operator Stop. PERF-06-2 retains its `FAIL` while the live cause remains unconfirmed. [Investigation and observations](../delivery/mj-h03-3/data/BLOCK_B1_EVIDENCE.md)

| Block | Scenario | Result | Prerequisite or evidence required |
| --- | --- | --- | --- |
| A | Host preflight and Release provenance | PASS | Windows 11 Home 26H2 build 26300.10075, x64. Standard interactive console and matching Release source verified. Individual diagnostic gaps are recorded below. |
| A | Live power-request inventory | BLOCKED | `powercfg /requests` denied access to the normal token. Use a separate authorized read-only diagnostic console and capture its results before starting the applicable runs. |
| B | PERF-03 Mouse Jiggler visible | INCONCLUSIVE | One of three trials supplied a full valid measurement and cleanup. The other two reached Stopped before the planned window finished. The operator reported following the Stop cue, with no matching cue timestamp in those two records. |
| B | PERF-04 Mouse Jiggler hidden | INCONCLUSIVE | One of three trials stayed hidden across the measurement. In the other two, all 67 observations reported a visible main window. |
| B | PERF-05 Keep Awake visible | PASS | Three full trials. SYSTEM was present only during Running in the sampled phases. DISPLAY was absent. Stopped, restored controls, own request release and Exit code 0 were confirmed. |
| B | PERF-06 Keep Awake hidden | INCONCLUSIVE | One full trial met sampling and cleanup criteria. In trial 2 the main window was visible and SYSTEM remained listed after Stopped. Trial 3 provided a full hidden series, then reached coordinated Exit without a recorded Stopped confirmation. Both processes exited code 0. |
| B | PERF-06-2 SYSTEM release before Exit | FAIL | Three complete post-Stop observations while PID 8684 was alive and before Exit listed the exact isolated path and reason, with DISPLAY absent. The request was absent in the first capture after process termination. Continuous state after the first Stopped observation and cause remain open. [Power evidence](../delivery/mj-h03-3/data/block-b/power-requests.csv) |
| B | REV-24 Tray-start physical movement | INCONCLUSIVE | A passive trace confirmed +1 px and −1 px horizontal travel near the first and second slots, with the main window foreground at Start. A supplemental trace began after Start. The only full hidden Mouse Jiggler trial had no cursor trace. [Physical observations](../delivery/mj-h03-3/DELIVERY_REPORT.md#resultados-nativos) |
| B.1 | PERF-06 SYSTEM release with verified continuous Stopped | FAIL | Both authorized attempts acquired SYSTEM with DISPLAY absent and failed ordinary cleanup. Neither supplied 30 seconds in confirmed Stopped with the same PID. The final post-exit read found zero own requests. [B.1 observations](../delivery/mj-h03-3/data/BLOCK_B1_EVIDENCE.md#december-4-resumption) |
| B.1 | PERF-03, PERF-04 and REV-24 recovery | NOT_EXECUTED | The two qualifying PERF-06 trials required to open the Mouse Jiggler gate were not obtained. |
| C | KA-09 Same plan on AC and battery | NOT_EXECUTED | Battery and S3 available. Record matched SYSTEM acquisition and release before and after the owner switches the AC supply. |
| C | KA-09 Modern Standby | NOT_APPLICABLE | The host firmware does not expose S0 Low Power Idle. This host can supply S3 evidence. |
| C | KA-IDLE S3 control A | NOT_EXECUTED | Show automatic sleep with MouJig stopped or absent. AC timer is zero. The proposed temporary timer and physical recovery require approval. |
| C | KA-IDLE S3 control B | NOT_EXECUTED | With A demonstrated, confirm SYSTEM and observe the awake result over the matched idle window. |
| C | KA-IDLE S3 control C | NOT_EXECUTED | Confirm Stop and request release, again observe automatic sleep, then verify restoration of the original timer and plan. |
| C | MJ-06 Existing monitor topology | NOT_EXECUTED | Existing primary, secondary displays and negative coordinates are available. Cover edges, corners, shared seams, exposed edges adjoining gaps and safe interior movement. |
| C | MJ-06 Cursor confinement | NOT_EXECUTED | Select an authorized harmless foreground fixture that can hold and release its own clip rectangle and report it. Observe eligible and suppressed slots. |
| C | MJ-06 Topology transition | NOT_EXECUTED | Separate approval for a physical or settings change. Re-capture the layout before and after and verify restoration. |
| C | MJ-07 Existing DPI and pointer settings | NOT_EXECUTED | Two 96 DPI displays and one 120 DPI display are available. Compare physically observed deltas with the pointer policy fixed. |
| C | MJ-07 Changed DPI or pointer settings | NOT_EXECUTED | Optional follow-up for an unresolved distinction or required contrast. Schedule only under separate approval identifying the original and temporary values. |
| D | SEC-01b Standard-user Release, same account and session | NOT_EXECUTED | Stopped preflight can establish launch context. The full case requires observing one primary, legitimate second-launch Restore, expected secondary exit and subsequent operability. |
| D | SEC-01b Restore during closing and recovery | NOT_EXECUTED | Under ordinary Release close timing, capture the actual overlap, acknowledgement or bounded failure, and subsequent legitimate Restore. Controlled transport tests remain historical managed evidence. |
| D | SEC-01b Different Windows session | BLOCKED | A second authorized Windows test session and a way to stage and correlate both processes are unconfirmed. |
| D | SEC-01b Different Windows account | BLOCKED | A separate approved test account is unconfirmed. Restrict reads and writes to the account's own test resources. |
| D | SEC-01b Remote IPC restriction | BLOCKED | An authorized remote observer and a pre-existing supported transport on a test environment are unconfirmed. ACL review is structural evidence. |
| D | SEC-04a Offline production Release | BLOCKED | An isolated offline Windows environment is unconfirmed. A main-station disconnect would require approval and an independent local procedure. |
| E | KA-10 Lock | NOT_EXECUTED | Individual owner authorization and a local unlock and recovery plan. Capture requests before the lock and after unlock. |
| E | KA-10 Explicit Sleep | NOT_EXECUTED | Individual owner authorization and local wake operator. Correlate request snapshots and Windows suspend/resume events. |
| E | KA-10 Shutdown | NOT_EXECUTED | Individual owner authorization, saved work, durable evidence and a subsequent boot operator. Verify termination and request state after boot. |
| E | STARTUP Effective Windows sign-in launch | BLOCKED | Temporary own HKCU entry and a sign-in transition require authorization. Use an approved persistent test identity with its own real LocalAppData. A manually launched child profile cannot isolate a process launched by Explorer. |

### Evidence retained from earlier milestones

- H01.4 closed its 16 essential native scenarios, including native power request registration and cleanup. The new S3 policy comparison, display geometry, mixed DPI, and disruptive operations remain separate. [H01.4 matrix](NATIVE_VALIDATION_MATRIX.md)
- H02.2 verified tray integration. Physical movement from a tray-started session remained unconfirmed. H02.3 verified Startup registration and rollback. Explorer's effective sign-in launch remained deferred. [Tray evidence](../delivery/mj-h02-2/DELIVERY_REPORT.md) · [Settings evidence](../delivery/mj-h02-3/DELIVERY_REPORT.md)
- H03.1 established managed and structural IPC checks. H03.2 established production Stopped measurements and managed Running baselines. H03.2c remains open. REV-23 remains `NOT_REPRODUCED` with unknown historical cause. Dialog GDI retention remains open, and RNF-02 remains aspirational. The 8- and 24-hour trials belong to H03.4. [Risk register](H03_RISK_REGISTER.md) · [Performance evidence](PERFORMANCE_RESOURCE_MATRIX.md)
