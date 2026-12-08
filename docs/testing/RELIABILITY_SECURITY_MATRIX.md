# MJ-H03.1 reliability and security verification

The baseline is `3e5b5105566863d5ab3eeb54fcf0cd6d97622c42`. Local evidence comes from the Release suite on Windows x64 build 26300 with SDK 10.0.404, the source review, and the inherited desktop checks. Engine and Windows integration tests use doubles. The IPC component tests use disposable, uniquely named same-account Windows resources. [Baseline CI](https://github.com/ijchavez/moujig/actions/runs/47110592052) · [R1.1 freeze](../design/DESKTOP_UI_FREEZE_R1_1.md)

## REL-01 — Session engine

| Check | Evidence and result |
| --- | --- |
| Admission, state and contention | `ConcurrentStartsReserveOnlyOneSession` and the duplicate-start test show that reserving the slot and publishing Starting occur under one lock. `StopDuringStartupCancelsWorkAndWaitsForPartialCleanup` and `StopWonDuringStartupEvenWhenTheStrategyReturnsSuccessfullyAfterCancellation` hold startup or cleanup with signals. No strategy reaches Running after Stop wins Starting. |
| Running, concurrent Stop and expiry | `StopCancelsARunningWaitThenRunsCleanup` and `ConcurrentStopsWaitForInFlightWorkAndShareOneCleanup` verify early Stop and shared completion. `ExpirationAndExplicitStopShareCleanup` advances `FakeTimeProvider` with work held open. It exercises each ordering and verifies frozen elapsed time, incomplete Stop during drain and one cleanup. The expiration test establishes a Running-relative deadline. |
| Natural completion, consecutive sessions and cooperative drain | `NaturalWorkCompletionAlsoReleasesResources` issues Stop during cleanup. `AStoppedSessionCannotPerformLaterWorkOrExpireTheNextSession` advances past the prior deadline while the next session owns the slot. Cleanup and successful Stop follow the completion of the strategy task and cancellation callbacks. |
| Failure and recovery | The suite exercises synchronous startup failure, faulted startup and work tasks, unexpected cancellation, cancellation callback exceptions, paired startup/cleanup failures and retained cleanup failure. `WorkFaultRemainsVisibleAndCanRecoverAfterSuccessfulCleanup` verifies reuse. `CleanupFaultRejectsRestartAndRepeatedStopsReportTheSameFailure` verifies the latch. |
| Clock failure and task ownership | Before the fix, `ElapsedTimeFailureCannotPreventCleanup` observed a synchronous throw during explicit Stop and a cleanup timeout after natural completion. Both now publish Faulted with the clock error and release the slot after cleanup. Source review traced the per-session cancellation source, three asynchronous completion sources and one-shot delay. The strategy contract requires all owned work to be represented by its task. [Lifecycle](../architecture/SESSION_LIFECYCLE.md) |

## REL-02 — Keep Awake

| Check | Evidence and result |
| --- | --- |
| Acquisition and cancellation | `FailedStartupReleasesExactlyTheAcquiredResources` covers Create, SYSTEM and DISPLAY failures. `CancellationBetweenNativeCallsStopsAcquisitionAndPreservesCleanup` and `StopDuringNativeStartupWaitsAndSkipsTheDisplayRequest` verify cancellation before the next operation and drain of in-flight acquisition. |
| Release, ownership and errors | `DisplayRequestIsOptionalAndBothCountsUseTheSameHandle` traces the owned handle and reverse clear order. `EveryCleanupOperationIsAttemptedAndAllFailuresAreReported`, `FailedClearIsReportedEvenWhenTheHandleCloses` and `ThrowingCancellationCallbackStillAllowsCleanup` verify that closure is attempted and failure is reported. The checked SafeHandle close runs after all borrowers drain. |
| Use across sessions | `EngineStopsOnDeadlineAndUsesAFreshHandleForTheNextSession` verifies fresh handle ownership and exactly one release per session. Actual power behavior and native handle observations remain in H03.3. |

## REL-03 — Mouse Jiggler

| Check | Evidence and result |
| --- | --- |
| Timing and cancellation | `WaitsForFullIntervalsAndConsecutiveSessionsStartFresh`, `CancellationBeforeFirstAttemptLeavesNoNativeWork` and `StopDrainsInFlightCallsAndCancelsTheRest` verify full first delay, no tick backlog after slow work, and absence of adapter work after Stop. |
| Ability to move and safety samples | `UnsafeOrUnknownSamplesSkipTheAttempt` covers activity, changed samples, desktop, foreground availability and cursor/clip/monitor uncertainty. The source checks GUI active window, capture and menu/move flags. `RecentTickRolloverCanYieldAnUnambiguousIdleSample` verifies tick arithmetic. |
| Geometry, input and errors | `MotionStaysInsideTheSampledMonitor` and `ConfinedCursorUsesOnlyAFittingDirection` cover gaps, negative origins, confinement and extreme integer coordinates. `HorizontalMoveUsesTheNativeInputUnionAndOnlyTheMoveFlag` checks the payload. `ShortOrInvalidInsertionFaultsWithoutRetryOrRestoration` verifies error handling. Native samples and insertion are separate, so human input or desktop/monitor changes can race the final call. Real displacement and mixed DPI remain REV-24, MJ-06 and MJ-07 in H03.3. |

## REL-04 — Desktop lifetime and reentrancy

| Check | Evidence and result |
| --- | --- |
| Commands and modal reentrancy | DI-01 and DI-02 exercise current and stale commands from the window, tray and hotkey handler, and Settings/About modality. `CloseCanBeCanceledAndWaitsForCleanupWithoutReentrancy`, `CloseDuringStartupCancelsStartupAndWaitsForRelease` and `FailedCleanupLocksAllModesAndRequiresExplicitExitDecision` exercise the coordinated close. |
| Save and close ordering | DI-02 keeps Settings and MainForm open during a gated save. DI-03 verifies stored values and Stopped on relaunch. Source review traced the debounced save chain and its final await, Settings' pending-save close guard, and the existing exit error dialog. |
| Lifetime and ownership | DI-04 records normal Release exit and restoration. Source review followed Program's scopes, MainForm timers/fonts/action bitmap, Settings/About fonts, tray icon/menu cache, static SystemEvents unsubscribe, guarded palette callback, and HotkeyWindow registration and handle. MainForm checks form state at restore and after asynchronous rendering resumes. The new dispatch-failure test covers the IPC side of the lifetime boundary. Native resource trends remain in H03.2. [DI-01 to DI-04](DESKTOP_INTEGRATION_MATRIX.md#cross-surface-scenarios) |

## SEC-01 — Single instance and IPC

| Check | Evidence and result |
| --- | --- |
| Admission and incomplete initialization | `SimultaneousAdmissionProducesOnePrimary` and `AdmissionRecoversAnAbandonedOwner` use temporary mutexes. `UnavailableChannelDoesNotReportRestore` covers an endpoint that never becomes ready. Program retains primary admission throughout setup and releases it when setup unwinds. |
| Account, network and session boundaries | `ProductionPipeAclAllowsOnlyTheOwnerAndDeniesNetworkLogons` checks descriptor owner and ACE identities/types. Source review confirms the access masks, client owner check, local address, first pipe instance, and server session query before parsing. `ClientFromAnotherWindowsSessionCannotRestoreTheWindow` uses a rejecting validator double over a temporary pipe. Live cross-account, cross-session and remote enforcement remain open for H04 D.2. |
| Messages, disconnect and bounded shutdown | `InvalidFramesAreRejectedAndTheListenerRemainsAvailable` covers wrong opcode and overlong message boundaries. `RestoreAcknowledgementWaitsForTheWindow`, `WindowDecliningRestoreDoesNotReturnSuccess` and `DisposingChannelCancelsPendingDispatchAndReleasesItsName` cover acknowledgement gating, decline, cancellation and endpoint reuse. Source review traced EOF, read/write exceptions, the two-second request and three-second client budgets, and final read after acknowledgement. Timing of disconnect at every validation boundary remains unverified dynamically. |
| Recovery after a dispatched request fails | `RestoreCanRetryAfterTheWindowDispatchFails` uses a valid request and injects an unavailable window callback. The original listener exited and threw on Dispose. After the fix the first request returns false, the same channel accepts the next request, and disposal completes. Accept or disconnect infrastructure failure remains distinct from a recoverable request failure. |

## SEC-02 — Local preferences

| Check | Evidence and result |
| --- | --- |
| Schema and bounded reads | Round-trip, invalid JSON and out-of-range option tests, unsupported-version protection, the legacy shortcut test, and `OversizedDocumentIsPreservedEvenDuringExplicitRecovery` exercise the complete-document fallback. Source review checked required fields, exact property casing, unknown and duplicate properties, type/range checks and the 64 KiB limit. The displacement test now rejects a quoted numeral using ordinary invalid-file recovery. |
| Write ownership and interruption | `InterruptedWriteLeavesTheEarlierFileIntact`, `ConcurrentWriterIsRejectedWhileLockedAndStaleAfterCommit` and `FileAccessFailureLeavesPreferencesUsableAndPreventsWriting` cover staged interruption, exclusive lock, revisions and inaccessible data. `ReplacementFailurePreservesTheOriginalAndReleasesTheWriteLock` induces a sharing violation, checks original bytes and cleanup, and retries successfully. Source review covers staging failures and per-user path assumptions. |
| Partial cross-resource effects | `FailedCommitRollsBackWindowsIntegrationsAndPreservesTheSavedFile` uses doubles for startup and hotkey with a dedicated temporary file. DI-02 shows the actual UI coordinates pending writes and close. An external writer can ignore the lock, and abrupt process termination between registry and file operations can leave a mismatch. [Preferences ADR](../adr/ADR-011-local-preferences.md) |

## SEC-03 — Windows startup and shortcut

| Check | Evidence and result |
| --- | --- |
| Startup path, ownership and compensation | `StartupRequiresAnExplicitWriteAndQuotesAnExecutablePathWithSpaces`, `StartupRejectsInvalidOrOversizedPathsBeforeChangingTheEntry`, `StartupDetectsAMovedExecutableAndRequiresExplicitCorrection` and `StartupPreservesForeignValues` exercise quoting, paths, explicit activation and ownership. `StartupCompensationPreservesAnExternallyChangedEntry` verifies the conditional replacement contract with a registry double. Effective sign-in behavior remains open for H04 D.2. |
| Hotkey admission, dispatch and exit | `HotkeyConflictKeepsPreviousRegistrationAndChangeReleasesIt`, `FailedShortcutReleaseKeepsOriginalAndDiscardsCandidate` and `RetainedCandidateNeverDispatchesAndIsReleasedOnDispose` cover conflict, release failure, retained candidates, stale or mismatched dispatch and cleanup. The import check verifies `MOD_NOREPEAT` structurally. The revision's supported modifiers remain covered by the existing tests and REV-25. Real OS message generation is outside this suite. |

## SEC-04 — Privacy and security surface

| Check | Evidence and result |
| --- | --- |
| Runtime surface | Production source and project review found no elevation request, service, driver, telemetry, automatic network client or personal activity record. The only product URL is opened by a user action through the default browser. The engine keeps current state and failures in memory and only preferences are persisted. |
| Dependencies and native allowlist | Evaluated NuGet graph has zero direct or transitive production packages. The tests have their own dependency graph. Reflection and source inspection cover 19 imports across the four Windows interop classes. |
| Build and assets | Three unchanged workflow actions are pinned by full commit SHA. Eleven production ICOs and the original Brand Kit match the baseline. These checks cover source and evaluated build inputs. Offline Release and restricted live Windows contexts are assigned to H04 D.2. The H03.3 matrix tracks hardware behavior. [Threat model](../architecture/THREAT_MODEL.md) · [Risk register](H03_RISK_REGISTER.md) |
