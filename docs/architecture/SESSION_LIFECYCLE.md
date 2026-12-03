# Managed session lifecycle

The managed engine owns one session slot across both modes. Application manages the lifecycle and each Windows adapter owns the resources it acquires. Desktop uses one engine throughout the life of the window.

| State | Entry | Exit |
| --- | --- | --- |
| Stopped | Initial state or a completed session with successful cleanup | Explicit Start reserves a session and enters Starting. Stop is a no-op. |
| Starting | Start reserved the slot and is acquiring resources | Successful startup enters Running if no Stop won the transition. Stop or an error enters Stopping. |
| Running | Startup succeeded | Stop, expiration, completion of work, or an error enters Stopping. |
| Stopping | The engine is settling work and resources | Successful cleanup enters Stopped if there was no fault, or Faulted if work failed. A cleanup failure enters Faulted with the slot retained. |
| Faulted | Startup, work, cancellation callbacks, or cleanup failed | Explicit Start can reserve a fresh session only after cleanup succeeded. A failed cleanup latches the engine and rejects Start. |

`SessionOptions` is immutable and validates mode and optional duration at construction. A duration must be positive and within the .NET delay timer limit. With `StartAsync(options)`, callers use the strategies registered at engine construction. An unregistered mode is invalid for that entry point. With `StartAsync(options, strategy)`, callers supply a prepared strategy for the selected mode. Construction has no native effects. Both entry points use the same slot and lifecycle. `GetStatus()` returns the snapshot and availability from a single lock acquisition. [Composition decision](../adr/ADR-009-desktop-session-composition.md)

- **Start** returns true once startup has completed and the session has entered Running. It returns false while a slot is already reserved, or when Stop wins during startup and cleanup succeeds. If startup or its cleanup fails before Running, Start throws and the snapshot captures the failure.
- **Stop** signals cancellation and waits for the ongoing operation and cleanup. Concurrent callers await the same completion. After successful cleanup they can safely proceed, including when an earlier work failure remains visible as Faulted. Stop throws when cleanup fails. Future Stop calls then surface the same failure without retrying cleanup.
- **Strategy** implements startup, cancellable work, and one cleanup attempt per accepted session. Cleanup must handle partial startup and complete only after releasing acquired resources. Startup and work return tasks that represent all their owned work. They must return promptly and may use asynchronous continuations on different threads. Cooperative cancellation should use the supplied token. A strategy that ignores cancellation keeps the engine in Stopping until its work settles.
- **Time** starts when Running is entered and freezes when Stopping is entered. Elapsed time uses monotonic timestamps. A one-shot delay requests a cooperative stop at the deadline and is canceled when the session ends. Startup and cleanup time are excluded. An expired session can remain Stopping while work drains. Calendar time never controls the deadline.

If the supplied clock fails while recording the final elapsed time, the engine still enters Stopping and drains and releases the strategy. It records the clock failure in the final Faulted snapshot. Stop still reports cleanup success or failure according to the release outcome.

The engine uses a short lock for state changes and runs strategy calls and cancellation callbacks outside that lock. A Stop can arrive between the final stop check and the invocation of `RunAsync`. Cancellation is cooperative. Stop waits for the phase task and the callbacks it starts before cleanup. No strategy work can continue after successful Stop when the strategy represents all of its work in its tasks. The synchronous prefix of a strategy call can execute on the caller's thread. Desktop awaits engine operations in event handlers. The Windows strategies schedule synchronous native work on worker threads.

## Keep Awake strategy

Give each `KeepAwakeStrategy` instance to a single engine and let the engine call Start, Run, and Stop in lifecycle order. `KeepAwakeOptions` always includes idle sleep prevention and defaults display retention to off. The strategy validates the session mode and queues synchronous Win32 acquisition on the thread pool. Checks before and between native calls skip further acquisition once cancellation is visible. An in-flight Win32 call can return after Stop is requested. The engine waits for it before cleanup.

`RunAsync` waits on the cancellation token without polling, generating input, or calling Windows. When Stop or the deadline wins, the engine drains the wait. `StopAsync` queues cleanup on the thread pool. It clears each acquired count in reverse order and attempts to close the handle even if a clear fails. Cleanup failures reach the caller and keep the engine faulted with the session slot retained. A subsequent Stop surfaces the same cleanup failure. See the [Windows API decision](../adr/ADR-004-native-windows-integration.md).

Traces to RF-01, RF-05, RF-06, RF-07, RF-14, RF-16, RNF-05, RNF-06, RNF-08, and RNF-09. Component tests verify the lifecycle with doubles. Windows power behavior and UI responsiveness require separate validation.

## Mouse Jiggler strategy

Give each `MouseJigglerStrategy` instance to a single engine. Start validates the mode and observes cancellation. The strategy owns immutable options and arms no timer or native work during Start. Run waits the full first interval and begins each subsequent delay after the previous attempt finishes. A worker performs each attempt synchronously with cancellation checks, so missed intervals never accumulate into a batch.

An attempt can request one small horizontal relative movement after sampling the console session, input desktop, recent activity, and geometry. A blocked or unknown safety check skips the attempt. Zero insertion or an unexpected event count ends Run with a fault visible in `Snapshot.Failure`. The engine cancels and waits for Run and its in-flight call before strategy Stop. The delay ends with cancellation, and the adapter owns no desktop handles or restorable pointer state. After successful engine Stop, the strategy makes no further native calls for that session. Windows may still deliver an event it already accepted. See the [Windows API decision](../adr/ADR-004-native-windows-integration.md#mouse-jiggler-decision).

Traces to RF-01, RF-02, RF-03, RF-05, RF-06, RF-14, RF-16, RNF-05, RNF-06, RNF-08, RNF-09, RNF-10, RNF-11, RNF-14, and RNF-15. Doubles exercise motion and cleanup decisions. H01.4 records essential interactive engine behavior in its test environment. [Native validation matrix](../testing/NATIVE_VALIDATION_MATRIX.md)
