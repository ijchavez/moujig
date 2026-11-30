# ADR-005 — Offline first and privacy

**Status** — Approved.

## Context and alternatives

The utility controls local Windows behavior. Accounts, hosted configuration, remote updates, crash uploaders and telemetry would introduce connectivity and personal-data concerns. The alternative is local execution with optional local settings in a future milestone.

## Decision and trade-offs

Keep runtime execution offline and free of telemetry, accounts, ads, and personal data collection. The product has no database, backend, or cloud dependency. Use CI and NuGet for development and validation only. Future preferences are local and should contain only data needed for application behavior. Updates and diagnostics are user-initiated, which limits the maintainers' visibility into production issues. Document how to share redacted evidence voluntarily.
