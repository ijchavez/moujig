# Managed session lifecycle

MJ-H01.1 implements a managed component for one session and one mode at a time. Mouse Jiggler and Keep Awake have separate strategy slots. Application owns their lifecycle, while adapters own the resources they acquire. The WinForms shell has no engine wiring.

| State | Entry | Exit |
| --- | --- | --- |
| Stopped | Initial state or a completed session with successful cleanup | Explicit Start reserves a session and enters Starting. Stop is a no-op. |
| Starting | Start reserved the slot and is acquiring resources | Successful startup enters Running if no Stop won the transition. Stop or an error enters Stopping. |
| Running | Startup succeeded | Stop, expiration, completion of work, or an error enters Stopping. |
| Stopping | The engine is settling work and resources | Successful cleanup enters Stopped if there was no fault, or Faulted if work failed. A cleanup failure enters Faulted with the slot retained. |
| Faulted | Startup, work, cancellation callbacks, or cleanup failed | Explicit Start can reserve a fresh session only after cleanup succeeded. A failed cleanup latches the engine and rejects Start. |

`SessionOptions` is immutable and validates the mode and duration at construction. Duration is optional. When supplied, it must be positive and within the limit of the .NET delay timer. The available strategies are supplied by mode at construction. A Start request with an unregistered mode is invalid.

- **Start** returns true once startup has completed and the session has entered Running. It returns false while a slot is already reserved, or when Stop wins during startup and cleanup succeeds. If startup or its cleanup fails before Running, Start throws and the snapshot captures the failure.
- **Stop** signals cancellation and waits for the ongoing operation and cleanup. Concurrent callers await the same completion. After successful cleanup they can safely proceed, including when an earlier work failure remains visible as Faulted. Stop throws when cleanup fails. Future Stop calls then surface the same failure without retrying cleanup.
- **Strategy** implements startup, cancellable work, and one cleanup attempt per accepted session. Cleanup must handle partial startup and complete only after releasing acquired resources. Startup and work return tasks that represent all their owned work. They must return promptly and may use asynchronous continuations on different threads. Cooperative cancellation should use the supplied token. A strategy that ignores cancellation keeps the engine in Stopping until its work settles.
- **Time** starts when Running is entered and freezes when Stopping is entered. Elapsed time uses monotonic timestamps. A one-shot delay requests a cooperative stop at the deadline and is canceled when the session ends. Startup and cleanup time are excluded. An expired session can remain Stopping while work drains. Calendar time never controls the deadline.

The engine uses a short lock for state changes and runs strategy calls and cancellation callbacks outside that lock. This protects the single session and allows concurrent Start and Stop to reach a predictable result. There is no polling timer or synthetic input. Native cleanup and any required thread affinity belong to a later adapter.

A one-shot `Task.Delay` fits a single session deadline. `PeriodicTimer` would add a tick loop with no current caller. The engine uses `StopAsync` for coordinated cleanup and fault reporting. An adapter can use `IAsyncDisposable` internally when it owns asynchronous resources.

Traces to RF-01, RF-06, RF-14, RF-16, RNF-05, RNF-06, RNF-08, and RNF-09. H01.1 verifies their managed behavior. Native system restoration and UI responsiveness require later integration evidence.
