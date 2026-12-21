# TStuff Infrastructure

Reusable .NET building blocks for Clean Architecture services: generic CRUD services, repositories for MongoDB and PostgreSQL, generic Web API controllers, notifications, and Auth0 user lookup.

This repo produces **NuGet packages, not a runnable application**. Libraries target `net10.0` and `net11.0` and live under `Net/`. Packages are published to nuget.org under the MIT license; no feed credentials are needed to use them.

## Packages

| Package | Purpose |
| --- | --- |
| `TStuff.Domain` | Entities, attributes, query contracts, exceptions |
| `TStuff.Application.Abstractions` | Repository and service interfaces |
| `TStuff.Application` | Generic CRUD services, authorizers, AES encryption, query extensions |
| `TStuff.Infrastructure.Data.Mongo` | MongoDB repositories and migrations |
| `TStuff.Infrastructure.Data.Postgres` | EF Core repositories and `TStuffDbContext` |
| `TStuff.Notifications` / `.Smtp` | Email contracts and the MailKit + Razor SMTP provider |
| `TStuff.Auth0` | `IUserService` over the Auth0 Management API |
| `TStuff.Presentation.WebApi` | Generic ASP.NET Core controller base classes |

## Getting started

Requires the .NET 11 SDK. From `Net/`:

```bash
dotnet build TStuff.sln -c Release
```

```bash
dotnet test TStuff.Application.Tests/TStuff.Application.Tests.csproj -c Release
```

There is nothing to launch — reference the projects from a consuming app, or write a test. The database integration tests need Docker (Mongo) or a local Postgres; see [.docs/testing.md](.docs/testing.md).

## Documentation

| Topic | Doc |
| --- | --- |
| Layers, dependency rules, project map | [.docs/architecture.md](.docs/architecture.md) |
| Prerequisites, building, consuming the packages | [.docs/local-development.md](.docs/local-development.md) |
| Test suite and how to run each part | [.docs/testing.md](.docs/testing.md) |
| Repositories, entities, encryption, migrations | [.docs/data-access.md](.docs/data-access.md) |
| Filtering, sorting, paging, search | [.docs/querying.md](.docs/querying.md) |
| Generic controllers and status code mapping | [.docs/web-api.md](.docs/web-api.md) |
| Identity, ownership, authorizers, Auth0 | [.docs/auth.md](.docs/auth.md) |
| Email and SMTP | [.docs/notifications.md](.docs/notifications.md) |
| Workflows, versioning, publishing | [.docs/ci-cd.md](.docs/ci-cd.md) |
| Code conventions | [.docs/conventions.md](.docs/conventions.md) |

AI coding agents: start at [AGENTS.md](AGENTS.md).

> **Heads up:** the GitHub Actions workflows are currently failing — they reference pre-rename project paths and pin the wrong SDK version. Details in [.docs/ci-cd.md](.docs/ci-cd.md).
