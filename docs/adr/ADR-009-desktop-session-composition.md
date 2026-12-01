# ADR-009 — Per-session Desktop strategy composition

**Status** — Accepted for MJ-H02.1 under the owner-approved R1 desktop scope.

Desktop needs to pass the user's settings to the Windows strategy for the next accepted session (REV-08). Each Windows strategy receives immutable options. The managed engine already owns admission, transitions, and the right to reuse its slot after cleanup.

Use one engine and add `StartAsync(SessionOptions, ISessionStrategy)`. Desktop's composition root provides constructors for Mouse Jiggler and Keep Awake. It prepares one matching strategy using validated options when the user explicitly starts. The constructor allocates managed objects. The engine acquires resources only by entering the strategy lifecycle after reserving the slot. A rejected start leaves its unused strategy untouched. Existing registry-based callers use the same admission path through the original overload.

`GetStatus()` returns a snapshot and slot availability together. A recoverable Faulted snapshot permits another start. A fault with unresolved cleanup retains the owning strategy and blocks both modes. Both Start entry points take the same lock and enforce availability at the point of admission. Desktop's check before construction saves incidental work and controls what the window displays.

Putting mode-specific settings in `SessionOptions` would couple the managed orchestration contract to the Windows implementations. Rebuilding the engine when options change would make cleanup ownership depend on Desktop. The prepared-strategy overload keeps both concerns in their owning layers. Callers supply a strategy for the selected mode and keep it exclusive to the engine. Logical use of the strategy begins at `StartAsync` after acceptance.
