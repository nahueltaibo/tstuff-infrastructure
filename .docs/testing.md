# Testing

There are **no e2e tests** in this repo — it ships libraries, not a deployable app. The suite is unit tests plus database integration tests. Anything described as "e2e" here means the integration tests below.

Framework: NUnit 4 + `Microsoft.NET.Test.Sdk`, with Moq, FluentAssertions (SMTP only), and Testcontainers (Mongo only).

## Test projects

| Project | Kind | External dependency |
| --- | --- | --- |
| `TStuff.Application.Tests` | Unit | none |
| `TStuff.Presentation.WebApi.Tests` | Unit | none |
| `TStuff.Auth0.Tests` | Unit | none — Auth0 SDK clients are pointed at a fake `HttpMessageHandler`, not a real tenant |
| `TStuff.Notifications.Smtp.Tests` | Unit + `[Explicit]` integration | SMTP server for the explicit ones |
| `TStuff.Infrastructure.Data.Mongo.Tests` | Integration | Docker (auto-managed) |
| `TStuff.Infrastructure.Data.Postgres.Tests` | Integration | Postgres on `localhost:5432` (manual) |

Run from `Net/`.

## Fast tests — no dependencies

```bash
dotnet test TStuff.Application.Tests/TStuff.Application.Tests.csproj -c Release
```

```bash
dotnet test TStuff.Presentation.WebApi.Tests/TStuff.Presentation.Tests.csproj -c Release
```

```bash
dotnet test TStuff.Auth0.Tests/TStuff.Auth0.Tests.csproj -c Release
```

```bash
dotnet test TStuff.Notifications.Smtp.Tests/TStuff.Notifications.Smtp.Tests.csproj -c Release
```

The project file for the presentation tests is `TStuff.Presentation.Tests.csproj` — it does not match its folder name.

## MongoDB integration tests — needs Docker

`MongoDbIntegrationTests` starts a `mongo:8.0` container via Testcontainers in `[OneTimeSetUp]` and disposes it afterwards. No manual setup; just have Docker running.

```bash
dotnet test TStuff.Infrastructure.Data.Mongo.Tests/TStuff.Infrastructure.Data.Mongo.Tests.csproj -c Release
```

## Postgres integration tests — needs a live server

These do **not** use Testcontainers. `PostgresDbIntegrationTests` connects to a hardcoded connection string and calls `Database.Migrate()`:

```
Host=localhost;Port=5432;Database=tstuff_integration_tests;Username=postgres;Password=postgres
```

Start a matching server first:

```bash
docker run --name tstuff-postgres-test -e POSTGRES_USER=postgres -e POSTGRES_PASSWORD=postgres -p 5432:5432 -d postgres:16
```

Then:

```bash
dotnet test TStuff.Infrastructure.Data.Postgres.Tests/TStuff.Infrastructure.Data.Postgres.Tests.csproj -c Release
```

The test database and schema are created by EF migrations on first run. Test data is cleaned between fixtures.

## Explicit SMTP tests

`SmtpEmailIntegrationTests` is `[Explicit]` and `[Category("Integration")]`, so it is skipped by default. It expects an SMTP sink on `localhost:25` (Papercut) — MailHog uses `1025` and needs the port changed in the fixture.

```bash
dotnet test TStuff.Notifications.Smtp.Tests/TStuff.Notifications.Smtp.Tests.csproj --filter "Category=Integration"
```

## Whole solution

```bash
dotnet test TStuff.sln -c Release
```

This only passes with both Docker and Postgres available. Prefer running individual projects.

## Conventions for new tests

- Arrange / Act / Assert, with NUnit's constraint model (`Assert.That(...)`).
- Mock at the repository boundary (`IRepository<E>`) for service tests; do not touch a real database in a unit test.
- A loose repository mock needs no setup for `TryCountAsync` / `TryMaterializeAsync` — the paged read path falls back to the synchronous one. A `MockBehavior.Strict` or `DefaultValue.Mock` double does need them set up; see [data-access.md](data-access.md#async-materialization).
- Integration tests for a new data provider inherit from that provider's `*DbIntegrationTests` base class.
- Anything requiring an external service that CI cannot provide must be `[Explicit]`.
