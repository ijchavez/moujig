# Roadmap

| Milestone | Scope | Evidence before progression |
| --- | --- | --- |
| MJ-H00 — Project Bootstrap | Architecture, solution, shell, public documentation, CI configuration and meaningful architecture checks. | Review the local [delivery report](../delivery/mj-h00/DELIVERY_REPORT.md) and validation evidence. |
| MJ-H00.1 — Repository Baseline & Bootstrap Closure | Baseline and publication checks. Document quality engineering ownership and the future E2E approach. | Review the [closure report](../delivery/mj-h00-1/DELIVERY_REPORT.md) and review the [verified baseline CI](https://github.com/ijchavez/moujig/actions/runs/46481676634). |
| MJ-H01 — Core Engine | Mouse Jiggler and Keep Awake engines, strategies, contracts, session lifecycle and unit tests. | Resolve native API choices in ADRs and verify independent lifecycle and cleanup. |
| MJ-H01.1 — Managed Session Engine | Session model, strategy contract, orchestration, cancellation, deadline and cleanup. | Review the [lifecycle contract](SESSION_LIFECYCLE.md) and managed tests. Native strategy integration remains a separate milestone. |
| MJ-H01.2 — Native Keep Awake Engine | Windows power requests, optional display retention, and session-scoped handle ownership. | Review the [Windows API decision](../adr/ADR-004-native-windows-integration.md) and [component tests](../testing/TEST_STRATEGY.md). Schedule controlled Windows validation with the owner. |
| MJ-H01.3 — Native Mouse Jiggler Engine | Motion-only Windows input, activity and desktop checks, and cancellable intervals. | Review the [Windows API decision](../adr/ADR-004-native-windows-integration.md) and [component tests](../testing/TEST_STRATEGY.md#mj-h013-verification). Validate both engines in an [owner-approved Windows run](../testing/TEST_STRATEGY.md#owner-approved-windows-check) before Desktop integration. |
| MJ-H02 — Desktop Experience | WinForms UI, system tray, preferences, controls, keyboard access and manual composition. | Use the native validation results when designing mode selection and session configuration. Verify the intended user journeys, accessibility and explicit Exit. |
| MJ-H03 — Reliability & QA | Integration, concurrency, security and long-run performance testing on Windows. | Record 8- and 24-hour results, CPU and memory evidence, and Windows scenario coverage. |
| MJ-H04 — Packaging & Distribution | Self-contained Windows x64 build, portable packaging, single-file evaluation and SHA-256 checksums. | Validate the artifact on a clean machine and document its contents. |
| MJ-H05 — Open Source Release | Final documentation, release readiness and owner approval for publishing 1.0.0. | Confirm copyright notice, supported Windows configurations and release evidence before publishing. |

## Quality engineering ownership

Developers own unit, architecture, and component integration tests. The product owner, as QA Automation Engineer, owns the future open-source C# E2E framework and its independent test project. FlaUI and xUnit are candidates for a later proof of concept. Codex implementation requires specific authorization from the owner.

Plan on-demand local black-box E2E runs against the built executable. Framework implementation is deferred until functional development is complete. Graphical E2E remains outside automatic development CI and uses no dedicated infrastructure or self-hosted runners. Keep automation dependencies out of the distributed product. Plan for testability and accessible controls from the desktop design stage. See the [test strategy](../testing/TEST_STRATEGY.md).

Windows 11 x64 is the initial platform. Review Windows 10 support later against the relevant Windows lifecycle and .NET 10 support matrix. See the [Microsoft .NET 10 supported OS list](https://github.com/dotnet/core/blob/main/release-notes/10.0/supported-os.md).
