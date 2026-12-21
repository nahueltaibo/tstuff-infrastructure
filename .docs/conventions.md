# Code Conventions

Follow the surrounding code first; this file records what that code actually does.

## Layout and naming

- Everything lives under `Net/`. One project per folder, folder name = assembly name.
- Namespaces follow the project name (`TStuff.Application.Services`, `TStuff.Infrastructure.Data.Mongo.Repositories`).
- Test projects are `<Project>.Tests` and mirror the source folder structure.
- New projects must be added to `Net/TStuff.sln` **and** to both CI workflows — see [ci-cd.md](ci-cd.md).

Two existing exceptions, left as-is: `TStuff.Presentation.WebApi.Tests/` contains `TStuff.Presentation.Tests.csproj`, and `TStuff.Presentation.WebApi/ConfigurationExtensions.cs` declares namespace `TStuff.WebApi`.

## C# style

- `net10.0;net11.0` for libraries (`net11.0` for tests), `ImplicitUsings` and `Nullable` enabled on every project.
- File-scoped namespaces are **not** used — block-scoped braces throughout.
- 4-space indentation, Allman braces.
- Generic type parameters are terse and positional: `E` for `Entity`, `UE` for `UserEntity`, `TModel` for template models.
- Constructor-injected dependencies are `protected readonly` or `private readonly` camelCase fields, assigned with `this.x = x`. A few older classes use `_underscore` — match the file you are in.
- Public members on base classes are `virtual` so consumers can override.
- Optional dependencies are expressed as nullable constructor parameters with a `null` default (`IAuthorizer<UE>? authorizer = null`), then null-checked at use.

## Nullability

`Nullable` is enabled but the codebase is not clean: several projects set `<NoWarn>1701;1702;8618</NoWarn>` and a couple of files start with `#nullable disable warnings`. The build emits dozens of nullable warnings.

Write new code null-clean. Do not bulk-fix existing warnings as part of an unrelated change.

## Dependency injection

Each library exposes its own registration extension and registers nothing outside its layer:

| Package | Entry point |
| --- | --- |
| `TStuff.Application` | `AddTStuffServices()` |
| `TStuff.Infrastructure.Data.Mongo` | `AddTStuffMongoRepositories()` |
| `TStuff.Infrastructure.Data.Postgres` | `AddTStuffPostgresRepositories<TContext>()` |
| `TStuff.Notifications.Smtp` | `AddTStuffNotificationsWithSmtp()` |

Open generics are registered as `services.AddScoped(typeof(IService<>), typeof(Service<>))`. Repositories and services are **scoped**; options and encryption are singletons.

## Errors

Throw the domain exceptions from `TStuff.Domain.Exceptions` (`BadRequestException`, `NotAuthorizedException`, `ForbiddenException`, `NotFoundException`, `ServiceUnavailableException`) rather than framework exceptions, so the presentation layer can map them. See [web-api.md](web-api.md).

Configuration and wiring mistakes fail fast in constructors with `ArgumentException` / `InvalidOperationException` and an actionable message — for example, a Mongo entity missing `[StoredIn]`, or `[Encrypted]` properties with no `IEncryptionService`.

## Public API changes

These are published packages. A change to an interface in `TStuff.Application.Abstractions` or to a controller/service signature breaks downstream consumers. Prefer additive changes, and prefer a virtual override point over editing an existing signature.
