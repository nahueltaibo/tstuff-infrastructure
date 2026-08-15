# Architecture

TStuff is a set of Clean Architecture building blocks distributed as NuGet packages. It is a **library set, not a runnable application** — there is no host, no `Program.cs`, no startup config. Consuming apps compose the pieces.

## Layers and dependency direction

```mermaid
flowchart TD
    P[Presentation<br>TStuff.Presentation.WebApi]
    A[Application<br>TStuff.Application]
    AA[Application.Abstractions<br>interfaces only]
    I[Infrastructure<br>Mongo / Postgres / Smtp / Auth0]
    D[Domain<br>TStuff.Domain]

    P --> A
    P --> AA
    A --> AA
    I --> AA
    A --> D
    AA --> D
    I --> D
```

Rules:

- `TStuff.Domain` depends on nothing. Entities, attributes, query contracts, exceptions.
- `TStuff.Application.Abstractions` holds interfaces only (`IRepository<E>`, `IService<E>`, `IAuthorizer<UE>`, …).
- Infrastructure implements abstractions; nothing depends on a concrete infrastructure package.
- Presentation depends on Application, never on Infrastructure.

## Project map

| Project | Role |
| --- | --- |
| `TStuff.Domain` | `Entity`, `UserEntity`, `User`, attributes, `QueryParameters`/`QueryResponse`, exceptions |
| `TStuff.Application.Abstractions` | Repository and service interfaces, `IUserIdProvider`, `IAuthorizer`, `IEncryptionService` |
| `TStuff.Application` | Generic CRUD services, `OwnerAuthorizer`, `AesEncryptionService`, LINQ query extensions |
| `TStuff.Infrastructure.Data.Mongo` | MongoDB repositories, BSON conventions, custom migration runner |
| `TStuff.Infrastructure.Data.Postgres` | EF Core repositories, `TStuffDbContext`, EF migrations |
| `TStuff.Notifications` | Provider-agnostic notification/email contracts |
| `TStuff.Notifications.Smtp` | MailKit sender + RazorLight template renderer |
| `TStuff.Auth0` | `IUserService` backed by the Auth0 Management API |
| `TStuff.Presentation.WebApi` | Generic ASP.NET Core controller base classes |
| `TStuff.Infrastructure.Smtp` | Legacy — only a stray `SmtpOptions`. Superseded by `TStuff.Notifications.Smtp` |

Test projects mirror the library names with a `.Tests` suffix. See [testing.md](testing.md).

## Core generic pipeline

`Controller<E>` → `IService<E>` → `IRepository<E>` → database.

Two entity families:

- `Entity` — plain entity, served by `ReadOnlyService<E>` / `Service<E>`.
- `UserEntity` — adds `OwnerId`, served by `UserEntityReadOnlyService<UE>` / `UserEntityService<UE>`, which apply an `IAuthorizer<UE>` when one is registered. See [auth.md](auth.md).

## Known drift

- CI workflows still reference pre-rename project paths. See [ci-cd.md](ci-cd.md).
- `TStuff.Presentation.WebApi/ConfigurationExtensions.cs` declares namespace `TStuff.WebApi` and its `AddTStuffControllers()` is a no-op.
- `TStuff.Notifications/README.md` documents a SendGrid provider that no longer exists; SMTP is the only provider.
