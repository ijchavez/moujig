# ADR-003 — Pragmatic modular architecture

**Status** — Approved. Concrete designs for sessions and adapters remain proposals until H01.

## Context and alternatives

Domain decisions should be testable without Windows or an interactive desktop. A single project reduces project count but would enforce Windows boundaries through conventions. A larger architecture with a dependency injection container, repositories, and factories would add concepts before their use cases exist.

## Decision and trade-offs

Create four production modules with the [documented dependency directions](../architecture/ARCHITECTURE.md). Add references as functionality requires them. Keep platform code in Infrastructure.Windows and composition in Desktop. Manual construction should suffice for the initial graph. Consider a strategy contract when the two modes share real lifecycle semantics. Separate assemblies improve dependency enforcement at the cost of a small amount of build configuration. H00 adds no speculative types.
