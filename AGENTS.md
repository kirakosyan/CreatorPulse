# Working on CreatorPulse

Read [README.md](README.md), [the product specification](docs/product-spec.md) and [the implementation plan](docs/implementation.md) first. Use [the technical design](docs/architecture.md) for integration decisions.

## Starting task

When asked to start implementation, pick the first unfinished milestone in the plan. The initial repository contains specifications, a design reference and a fixture. Milestone 1 builds the portable .NET model, preview and tests. Preserve a working offline path as native platforms are added.

## Engineering conventions

- Use C# with nullable reference types enabled for the shared model. Keep OS libraries, persistence, network calls and UI types out of the core calculation code.
- Keep platform-specific rendering native. Avoid requiring mobile workloads to build or test the shared solution.
- Use the repository fixture for examples. Add small synthetic edge cases for missing data, zero denominators and negative growth.
- Keep the current subscriber count separate from period growth. Convert minutes to hours once. Preserve the report end date, even when the device refreshes later.
- Never commit credentials, real channel reports, signing material, OAuth tokens or personal data. Keep private data out of logs, screenshots and sample files.
- Keep billing and marketing proposals in [product direction](docs/product-direction.md) separate from the current implementation scope.

## Before finishing a change

Run the relevant build, test and preview commands in the implementation plan. Update the documentation if a command or contract changes. Report what passed, what failed, and which platform checks still require a device or different host. Keep generated build outputs out of commits.
