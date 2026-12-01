# Desktop wireframes

Text wireframes record the R1 hierarchy and intent. They are design references. Native controls, DPI and fonts determine final geometry.

```text
┌─ MouJig ──────────────────────────────┐
│ [mark] MouJig                         │
│        Move less. Stay awake.         │
│ ┌───────────────────────────────────┐ │
│ │ [state icon] Stopped               │ │
│ └───────────────────────────────────┘ │
│ Mode                                  │
│ [ Mouse Jiggler                   ▾ ] │
│ Small cursor movements during         │
│ eligible idle intervals.              │
│ Interval              Nominal movement│
│ [ 30 seconds    ▾ ]   [ 2 px      ▾ ] │
│ Actual movement can vary in Windows.  │
│ Maximum duration                      │
│ [ 30 minutes                      ▾ ] │
│ [           Start session           ] │
│                                       │
│ v0.1.0 · MIT               Repository │
└───────────────────────────────────────┘
```

```text
┌─ MouJig ──────────────────────────────┐
│ [mark] MouJig                         │
│        Move less. Stay awake.         │
│ ┌───────────────────────────────────┐ │
│ │ [state icon] Running      00:02:18 │ │
│ └───────────────────────────────────┘ │
│ Mode                                  │
│ [ Keep Awake                      ▾ ] │
│ Requests prevention of automatic      │
│ system sleep.                         │
│ [ ] Keep display on                   │
│                                       │
│ Maximum duration                      │
│ [ 30 minutes                      ▾ ] │
│ [           Stop session            ] │
│                                       │
│ v0.1.0 · MIT               Repository │
└───────────────────────────────────────┘
```

Mode and duration controls are locked in the Running example. The elapsed time appears in the status panel when applicable. Fault text and a diagnostic details action appear between the primary action and footer when needed.
