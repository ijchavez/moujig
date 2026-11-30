# ADR-001 — C# and .NET 10 LTS

**Status** — Approved. .NET 10, C# 14, and Windows x64 confirmed in A01.

## Context and alternatives

MouJig needs a maintained Windows desktop stack, official platform APIs, and a toolchain that supports local and CI builds. Earlier .NET LTS versions would give a shorter remaining maintenance window. .NET 11 is installed alongside .NET 10 on the owner machine and has a different support cadence. Java and JavaScript stacks would need more integration and runtime packaging to meet the native desktop goals.

## Decision and trade-offs

Target .NET 10 LTS with C# 14. Pin the minimum SDK to the installed and published `10.0.404`. `latestFeature` accepts eligible newer feature bands or patches within 10.0. Prereleases are disabled. The Windows x64 shell build uses the .NET 10 Desktop Runtime. A later SDK within the selected family may change diagnostic details, so record the SDK actually resolved in validation evidence. Reevaluate end-user requirements when testing portable packaging.

See [Microsoft's .NET 10 download page](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) and the [SDK resolver policy](https://learn.microsoft.com/en-us/dotnet/core/tools/global-json).
