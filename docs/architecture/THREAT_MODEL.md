# MouJig local threat model

MouJig is a standard-user Windows desktop utility. The primary instance composes a WinForms UI, one session engine, and the Windows adapters. The model covers the R1.1 freeze and its local operating environment. [Requirements](REQUIREMENTS.md) · [R1.1 freeze](../design/DESKTOP_UI_FREEZE_R1_1.md)

## Assets and authority

| Asset or boundary | Inputs, authority and protection |
| --- | --- |
| User control and session slot | The user selects the mode and starts explicitly. The window, tray and an enabled shortcut go through the same session authority. Only one strategy is admitted and every process begins Stopped. A cleanup failure retains the slot. |
| Power requests and cursor | The power adapter acquires system and optional display requests on a handle owned by the current strategy. It clears those counts and closes the handle. The mouse adapter samples activity and desktop conditions, and submits only relative horizontal movement. It uses transient ticks and coordinates in memory. |
| Desktop process resources | The primary owns the main form and modals, timers, tray resources and the hotkey message window. The session engine owns cancellation, deadline and completion state. These lifetimes follow coordinated Exit or Windows process cleanup. |
| Local files | The per-user LocalAppData directory holds versioned preferences, a write-lock file, temporary staging files and explicit recovery copies. Preferences describe future sessions. The store treats file contents as untrusted and bounds size, validates schema and choices, and uses an exclusive lock and content revision to coordinate writers. |
| Per-user startup and shortcut | Explicit Settings applies an optional HKCU startup value and an optional window-bound Win32 registration. The startup marker recognizes the app's command format and the previous entry is checked on replacement and compensation. Hotkey dispatch checks the current registration ID and chord. |
| User and session boundary | The mutex is scoped to the current Windows account and session. The pipe name incorporates both, the client verifies server ownership, the server applies an owner-specific ACL with a Network SID deny, and the client Windows session is checked before reading. The bounded protocol requests restoration only. |
| Release inputs and browser handoff | The build uses framework dependencies in production, an explicit native API allowlist and pinned CI actions. The fixed repository URL is passed to the default browser when the user activates its link. The browser, Windows and CI supply their own security guarantees. |

## Trust assumptions and residual exposure

- Windows account isolation, the interactive desktop, the .NET runtime and the user's own filesystem and registry are trusted to enforce their documented policies. Code already running as the same user may control user-owned files and settings. The pipe is not an authentication boundary against that account's own processes. Restoration acknowledges visibility subject to Windows foreground rules.
- The preferences path comes from the process's LocalAppData environment or Windows' special-folder lookup. Installer or process-environment manipulation, directory redirection and deliberate changes by the same account sit outside the current threat boundary. An external editor may ignore the app lock. A revision comparison detects observed changes, while Windows registry and file replacement operations can diverge on abrupt termination.
- Interop samples and submission are separate Windows operations. Desktop, activity, capture, confinement and monitor information can change between samples. OS integrity levels and policy can also prevent input, shortcut registration, power behavior or startup.
- A useful subset of cleanup depends on cooperative strategy completion and Windows accepting releases. Failures stay visible and prevent fresh admission if ownership is unresolved. Resource pressure, Explorer restarts and long-run stability need the measured H03 evidence.

## Evidence

Source and evaluated project review during H03.1 found no elevation mechanism, service, driver, telemetry, activity history or automatic network connection in the product. The build and CI have their own network access for test dependencies and verification. Temporary same-account IPC tests exercise the protocol and shutdown, while security descriptor and native entry-point counts are structural evidence. H03.3 retains the offline Release run and live standard-user, session, network and native Windows checks. [Verification matrix](../testing/RELIABILITY_SECURITY_MATRIX.md) · [Risk register](../testing/H03_RISK_REGISTER.md) · [Offline decision](../adr/ADR-005-offline-first-and-privacy.md)

H03.3 preflight identified one active local console using a standard token. A second authorized identity, an additional test session and a suitable offline or remote Windows environment remain unconfirmed. The [H03.3 matrix](../testing/H03_NATIVE_HARDWARE_MATRIX.md) records the individual dynamic outcomes.
