# Local Development

## Prerequisites

- .NET SDK 10.x (all projects target `net10.0`)
- Docker — only for the MongoDB integration tests
- A local PostgreSQL on `localhost:5432` — only for the Postgres integration tests
- `dotnet-ef` tool — only when changing Postgres entities

All commands below run from the `Net/` directory.

## Build

```bash
dotnet build TStuff.sln -c Release
```

The build is warning-heavy (nullable + analyzer warnings) but must stay at **0 errors**. Do not "fix" unrelated warnings as drive-by changes.

## Run the fast tests

```bash
dotnet test TStuff.Application.Tests/TStuff.Application.Tests.csproj -c Release
```

Full test matrix and container requirements: [testing.md](testing.md).

## There is nothing to "run"

This repo produces libraries only. To exercise a change end to end, either write a test or reference the project from a consuming application.

## Consuming the packages

Packages are published to GitHub Packages. Add the feed once:

```bash
dotnet nuget add source --username <your-github-user> --password <github-pat> --store-password-in-clear-text --name github "https://nuget.pkg.github.com/nahueltaibo/index.json"
```

The PAT needs `read:packages`. See [ci-cd.md](ci-cd.md) for how versions are produced.

## Wiring in a consuming app

```csharp
// Application services
builder.Services.AddTStuffServices();

// Pick one data provider
builder.Services.AddTStuffMongoRepositories();       // also register IMongoDatabase yourself
builder.Services.AddTStuffPostgresRepositories<MyAppDbContext>(connectionString);

// Optional pieces
builder.Services.AddTStuffNotificationsWithSmtp(builder.Configuration);
builder.Services.AddSingleton<IEncryptionService>(new AesEncryptionService(key));
builder.Services.AddScoped<IUserIdProvider, MyUserIdProvider>();
```

`AddTStuffMongoRepositories()` does **not** register `IMongoClient`/`IMongoDatabase` — the consuming app must. Details in [data-access.md](data-access.md).
