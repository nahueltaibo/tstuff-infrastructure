# Data Access

All persistence goes through two interfaces in `TStuff.Application.Abstractions`:

- `IReadOnlyRepository<E>` — `GetAll()` (returns `IQueryable<E>`), `GetById(Async)`, `GetByIds(Async)`, `PostProcessQueryResults`, `TryCountAsync` / `TryMaterializeAsync`
- `IRepository<E> : IReadOnlyRepository<E>` — add / update / upsert / delete, single and range, sync and async

`GetAll()` deliberately returns `IQueryable<E>` so filtering, sorting and paging are pushed to the database. See [querying.md](querying.md).

## Async materialization

`GetAll()` returns a bare `IQueryable<E>`, and the async LINQ operators that can execute it are
provider-specific — `TStuff.Application` is not allowed to reference either provider package. So the
repository contract carries the escape hatch, because the repository is the only place that knows which
provider it is talking to:

```csharp
Task<int?>     TryCountAsync(IQueryable<E> query, CancellationToken ct = default);
Task<List<E>?> TryMaterializeAsync(IQueryable<E> query, CancellationToken ct = default);
```

**A `null` return means "not materialized asynchronously — caller, use the synchronous path."** It is not
an error and nothing is thrown. `BaseReadOnlyService<E>` acts on it by falling back to `query.Count()` /
`query.ToList()`, so a paged read always produces correct results whatever the repository does.

Both members ship with a default interface implementation that does exactly that synchronous work, so
**adding them broke nothing**: a downstream type that implements `IReadOnlyRepository<E>` by hand keeps
compiling and keeps returning correct results with no source change.

Two consequences worth knowing:

- **A custom repository that does not override them keeps blocking a thread pool thread per round trip.**
  It stays correct, just not faster. Override both to get the async path.
- **When you override, guard with a type test before calling the async extension** — never by catching an
  exception. A downstream `IAuthorizer<UE>` or a service override can hand back an in-memory or otherwise
  re-composed queryable that the provider cannot execute. Return `null` for it. Exception-driven detection
  is wrong here twice over: EF Core throws `InvalidOperationException` where MongoDB.Driver throws
  `ArgumentException`, and catching either broadly would swallow genuine query-translation failures.

The shipped repositories are the template:

| Repository | Guard | Async call |
| --- | --- | --- |
| `ReadOnlyPostgresRepository<E>` | `query is IAsyncEnumerable<E> && query.Provider is IAsyncQueryProvider` | EF Core `CountAsync` / `ToListAsync` |
| `ReadOnlyMongoRepository<E>` | `query is IAsyncCursorSource<E>` | `MongoQueryable` `CountAsync` / `ToListAsync` |

EF Core needs both halves because its two extensions guard on different things: `ToListAsync` requires an
`IAsyncEnumerable<T>` source, `CountAsync` requires an `IAsyncQueryProvider`.

Test doubles: an unconfigured loose `Mock<IReadOnlyRepository<E>>` needs no setup for these members. Moq
intercepts default interface members, so the default body does not run — but Moq's own default for a
nullable return is `null`, which is exactly the "not handled" sentinel, so the service falls back and the
results stay correct. This is why the return types are nullable, and it is why they must stay that way: a
non-nullable `Task<int>` would yield `0` and a silently wrong `TotalItems`. A `MockBehavior.Strict` double
of `IReadOnlyRepository<E>` will throw on these members unless you set them up, as it would for any
interface member. A double configured with `DefaultValue.Mock` needs them set up too, for the opposite
reason: it returns a non-null empty list from `TryMaterializeAsync`, so the sentinel never fires and the
paged read comes back with empty `Data` and a correct `TotalItems`.

## Entity model

```csharp
public class Entity           // TStuff.Domain.Entities
{
    public string? Id { get; set; }
    public DateTime? CreatedOn { get; set; }
    public DateTime? UpdatedOn { get; set; }
}

public class UserEntity : Entity
{
    public string? OwnerId { get; set; }
}
```

Timestamps are set by the infrastructure, not by callers.

## Attributes

| Attribute | Target | Effect |
| --- | --- | --- |
| `[StoredIn("name")]` | class | Collection name. **Required by Mongo repositories** — they throw without it. Unused by Postgres. |
| `[Encrypted]` | property | Field-level encryption on write, decryption on read. |
| `[QuickSearchable]` | property | Property participates in `QueryParameters.SearchTerm`. |

## Field-level encryption

`AesEncryptionService` (AES, random IV prefixed to the ciphertext, key derived via MD5 of the passphrase) implements `IEncryptionService`.

If an entity has any `[Encrypted]` property and no `IEncryptionService` is registered, the repository constructor throws. Register it before the repositories:

```csharp
builder.Services.AddSingleton<IEncryptionService>(new AesEncryptionService(key));
```

Decryption of query results happens after materialization, via `PostProcessQueryResults` / the service layer — not inside the `IQueryable`. Encrypted properties therefore cannot be filtered or sorted on server-side.

### Write semantics

Encryption happens inside an `EncryptForWrite` / `EncryptForWriteRange` scope in the repository base classes. The entity is encrypted for the write and the caller's plaintext is restored when the scope closes, so:

- After any write, the instance you passed in still holds plaintext.
- Saving the same instance repeatedly is safe. It used to double-encrypt and corrupt the stored value.
- Under Postgres, an entity that had encrypted properties is **detached** from the `DbContext` once written. Restoring plaintext onto a still-tracked entity would leave it `Modified` against a ciphertext snapshot, and the next `SaveChanges` would write plaintext to the database.

Any new write path must go through one of those scopes rather than calling `ProcessEncryption(entity, true)` directly. `EncryptionRoundTripTests` in both data test projects locks this down.

## MongoDB

`AddTStuffMongoRepositories()` registers the repositories, BSON conventions (string `Id` ↔ ObjectId), the migration runner, and discovers `IMigration` implementations across loaded assemblies.

It does **not** register `IMongoClient` or `IMongoDatabase`. The consuming app must:

```csharp
builder.Services.AddSingleton<IMongoClient>(_ => new MongoClient(connectionString));
builder.Services.AddScoped(sp => sp.GetRequiredService<IMongoClient>().GetDatabase(databaseName));
builder.Services.AddTStuffMongoRepositories();
```

### Mongo migrations

Implement `IMigration` (`Version`, `Description`, `UpAsync`, `DownAsync`). Applied versions are tracked in the `__migrations` collection; duplicate `Version` values fail fast at startup.

```csharp
await app.RunMongoMigrationsAsync();
```

## PostgreSQL

EF Core 9 with Npgsql. Consumers subclass `TStuffDbContext` and expose `DbSet<T>` properties:

```csharp
public class MyAppDbContext : TStuffDbContext
{
    public MyAppDbContext(DbContextOptions<MyAppDbContext> options) : base(options) { }

    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);   // required — configures keys and timestamps
        // custom indexes and constraints here
    }
}
```

`TStuffDbContext.OnModelCreating` maps every `Entity` subtype: `Id` becomes a `uuid` column defaulted to `gen_random_uuid()` with a string↔Guid converter, and `CreatedOn`/`UpdatedOn` become `timestamp with time zone`. `SaveChanges(Async)` stamps the timestamps.

Registration and migrations:

```csharp
builder.Services.AddTStuffPostgresRepositories<MyAppDbContext>(connectionString);

await app.ApplyPostgresMigrationsAsync<MyAppDbContext>();
```

`EnsureDatabaseCreatedAsync` exists but is `[Obsolete]` — it bypasses migrations and causes schema drift.

Creating a migration requires an `IDesignTimeDbContextFactory<T>` in the project (see `TestDbContextFactory` in the Postgres test project):

```bash
dotnet ef migrations add MigrationName
```

Reads use `AsNoTracking` by default; tracking is enabled for writes.

Longer provider-specific reference: `Net/TStuff.Infrastructure.Data.Postgres/README.md`.
