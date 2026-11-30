# ADR-008 — Testing and CI

**Status** — xUnit and GitHub Actions approved. First remote workflow execution is pending a repository and owner authorization.

## Context and alternatives

The H00 scaffold needs a repeatable check for the actual project boundaries and solution membership. Manual review alone would miss regressions easily. An architecture library would add a dependency for checks that can inspect the existing project declarations. UI automation and native testing will make sense once the product has more behavior.

## Decision and trade-offs

Use xUnit v3 with VSTest for the plain `dotnet test` and TRX workflow. The MTP-off variant avoids pulling in Microsoft Testing Platform and its optional telemetry stack. Pin test package versions and use the SDK analyzers for production and tests. The Windows GitHub Actions job restores, builds Release, executes tests, requires executed results, and uploads the TRX. Use `contents: read`, GitHub-hosted `windows-2025`, and commit-pinned first-party actions. Keeping CI focused omits deployment and performance coverage at this stage. Architecture tests inspect declared metadata, so review any future imports that can introduce dependencies. See the [test strategy](../testing/TEST_STRATEGY.md).

Sources for the workflow include the [runner reference](https://docs.github.com/en/actions/reference/runners/github-hosted-runners), [Checkout v7.0.1](https://github.com/actions/checkout/releases/tag/v7.0.1), [Setup .NET v6.1.0](https://github.com/actions/setup-dotnet/releases/tag/v6.1.0), and [Upload Artifact v7.0.2](https://github.com/actions/upload-artifact/releases/tag/v7.0.2). See [xUnit runner options](https://xunit.net/docs/getting-started/v3/microsoft-testing-platform).
