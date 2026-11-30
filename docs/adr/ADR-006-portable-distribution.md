# ADR-006 — Portable distribution

**Status** — Portable distribution approved as a goal. Packaging details are pending MJ-H04 validation.

## Context and alternatives

The product should run under a standard Windows x64 account without an installer. A framework-dependent build is smaller and requires the matching Desktop Runtime. A self-contained folder includes the runtime and comes with a larger artifact size and a need to ship runtime security updates. A self-contained single-file build can simplify distribution but may change startup and extraction behavior.

## Decision and trade-offs

Use framework-dependent local builds during H00. Evaluate a self-contained x64 folder and single-file publish during H04. Compare size, cold startup, extraction, temporary files, runtime servicing, tamper evidence and offline execution on a clean machine. Plan SHA-256 checksums and owner-approved distribution through GitHub Releases. H00 produces local build output only for verification.

See [Microsoft's .NET publishing options](https://learn.microsoft.com/en-us/dotnet/core/deploying/).
