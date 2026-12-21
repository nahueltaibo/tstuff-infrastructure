# AGENTS.md

Instructions for AI coding agents (Claude Code, GitHub Copilot) working in this repo.

## What this is

A set of reusable .NET Clean Architecture libraries published as NuGet packages — **not an application**. No host, no `Program.cs`, nothing to run. Libraries target `net10.0;net11.0` (tests `net11.0`) and live under `Net/`. Packages are public on nuget.org.

Start with [.docs/architecture.md](.docs/architecture.md), then the area doc for whatever you are touching.

## Commands

Run from `Net/`.

```bash
dotnet build TStuff.sln -c Release
```

```bash
dotnet test TStuff.Application.Tests/TStuff.Application.Tests.csproj -c Release
```

Fast, dependency-free test projects: `TStuff.Application.Tests`, `TStuff.Presentation.WebApi.Tests`, `TStuff.Auth0.Tests`, `TStuff.Notifications.Smtp.Tests`. The Mongo tests need Docker, the Postgres tests need a live Postgres on `localhost:5432`, and `dotnet test TStuff.sln` needs both — see [.docs/testing.md](.docs/testing.md).

## Rules

- **Respect the layers.** Domain depends on nothing; Application depends on Abstractions; Infrastructure implements Abstractions; Presentation never references Infrastructure. Adding a reference that violates this is a bug, not a shortcut.
- **These are published packages.** Changing a public interface or signature breaks downstream consumers. Prefer additive changes and virtual override points.
- **Match the file you are in.** Block-scoped namespaces, 4-space indent, Allman braces, `E`/`UE` generic parameters. Details in [.docs/conventions.md](.docs/conventions.md).
- **Do not bulk-fix the existing nullable warnings.** The build emits dozens of them and must stay at 0 errors. Write new code null-clean; leave the rest alone unless that is the task.
- **Adding a project?** Add it to `Net/TStuff.sln`; if it is a library, also add it to the Pack step in `tstuff-net-ci.yml`.
- **Two target frameworks.** Framework-aligned references (Microsoft.Extensions.*, EF Core, Npgsql) are split into `net10.0` and `net11.0` item groups. Keep the `net10.0` group on 10.x so existing .NET 10 consumers keep working.
- **Verify before claiming.** Build and run the affected tests; report failures with the actual output.

## Known drift — do not "helpfully" paper over

These are real and documented; fix them only if asked:

- `TStuff.Notifications/README.md` documents a SendGrid provider that no longer exists.
- `TStuff.Infrastructure.Smtp` is a legacy stub superseded by `TStuff.Notifications.Smtp`.
- `AddTStuffControllers()` is a no-op and its file uses namespace `TStuff.WebApi`.
- `TStuff.Presentation.WebApi.Tests/` contains `TStuff.Presentation.Tests.csproj`.

## Docs

| Topic | Doc |
| --- | --- |
| Layers, dependency rules, project map | [.docs/architecture.md](.docs/architecture.md) |
| Prerequisites, building, consuming packages | [.docs/local-development.md](.docs/local-development.md) |
| Test suite and container requirements | [.docs/testing.md](.docs/testing.md) |
| Repositories, entities, encryption, migrations | [.docs/data-access.md](.docs/data-access.md) |
| Filtering, sorting, paging, search | [.docs/querying.md](.docs/querying.md) |
| Generic controllers and status code mapping | [.docs/web-api.md](.docs/web-api.md) |
| Identity, ownership, authorizers, Auth0 | [.docs/auth.md](.docs/auth.md) |
| Email and SMTP | [.docs/notifications.md](.docs/notifications.md) |
| Workflows, versioning, publishing | [.docs/ci-cd.md](.docs/ci-cd.md) |
| Code conventions | [.docs/conventions.md](.docs/conventions.md) |

Keep this file and the `.docs/` files updated when the behavior they describe changes.
