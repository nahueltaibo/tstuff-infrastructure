# Async Paged Query Materialization

## Goal

Make the paged read path genuinely asynchronous so that a `GET /` request no longer parks a thread pool thread for the duration of its database round trips. Today `ReadOnlyService<E>.GetAllAsync` and `UserEntityReadOnlyService<UE>.GetAllAsync` — the code behind every list endpoint the generic controllers serve — call `Count()` and `ToList()` synchronously. Under EF Core/Npgsql and the Mongo driver, each call blocks a pooled thread, so a consuming application's read concurrency is capped by thread pool growth rate (roughly one new thread per 500 ms once the pool is saturated) instead of by its connection pool.

The fix must land inside the layering: `IReadOnlyRepository<E>.GetAll()` returns a bare `IQueryable<E>`, and `CountAsync`/`ToListAsync` are provider-specific extension methods that `TStuff.Application` is not permitted to reference. The async escape hatch therefore has to be introduced at the repository contract, where the provider is known.

Delivering this also unblocks any downstream work that depends on a non-blocking read path.

## Spec

### Current behavior

`Net/TStuff.Application/Services/ReadOnlyService.cs:43-49` and `Net/TStuff.Application/Services/UserEntityReadOnlyService.cs:49-54` both run:

```csharp
var totalCount = query.Count();                  // blocking round trip
query = query.ApplyPaging(page, pageSize);
var data = query.ToList();                       // blocking round trip
```

and then `return await Task.FromResult(response);`. The `Async` suffix is decorative — nothing is ever awaited over I/O.

### Expected behavior

Both paged `GetAllAsync(QueryParameters?)` overloads perform their count and their materialization asynchronously, awaiting real provider I/O, releasing the calling thread for the duration of each round trip.

### Scope

- Introduce an async materialization capability on the repository contract in `TStuff.Application.Abstractions`. **Decided by `df.solution-architect`: shape B, the narrow materialization pair, with nullable sentinel returns.** The request offered a paged `Task<QueryResponse<E>> QueryAsync(QueryParameters)` (shape A) as the alternative; it was rejected because its default-implementation body needs `ExpressionHelper`, which is unreachable from `TStuff.Application.Abstractions`, and because it would duplicate the query pipeline per provider and force `IAuthorizer<UE>` composition into infrastructure. The contract is:

  ```csharp
  Task<int?>     TryCountAsync(IQueryable<E> query, CancellationToken ct = default) => Task.FromResult<int?>(query.Count());
  Task<List<E>?> TryMaterializeAsync(IQueryable<E> query, CancellationToken ct = default) => Task.FromResult<List<E>?>(query.ToList());
  ```

  A `null` return means "not materialized asynchronously — caller, use the synchronous path". The nullable return type is load-bearing, not stylistic; see the compatibility constraint below. Full reasoning in `architecture.md`, Decision 1.
- Implement the new members in `ReadOnlyPostgresRepository<E>` (EF Core `CountAsync`/`ToListAsync`) and `ReadOnlyMongoRepository<E>` (MongoDB driver async LINQ), each guarding with a type test before calling the async extension and returning `null` when the queryable is not provider-backed.
- Rewrite the two paged `GetAllAsync(QueryParameters?)` overloads to await the new path, removing the `Task.FromResult` wrapper.
- Preserve the existing pipeline order from `.docs/querying.md`: search → filter → sort → count (before paging) → page → materialize → `PostProcessQueryResults` decryption.
- Preserve authorization: `UserEntityReadOnlyService` must still apply `IAuthorizer<UE>.ApplyAuthorizationFilter` before counting.
- Provide a safe path for `IQueryable<E>` instances that are not backed by the provider's async infrastructure. A downstream `IAuthorizer<UE>` or an overriding service may hand back an in-memory or otherwise re-composed queryable. Detection must be a **type test performed before the async extension is called**, not exception-driven: EF Core throws `InvalidOperationException` but MongoDB.Driver throws `ArgumentException`, and catching either broadly would swallow genuine query-translation failures. The provider returns the `null` sentinel and the service falls back to the synchronous path.
- Update `.docs/data-access.md`, `.docs/querying.md` (the "Caveats" note about `Count()`), and any affected `README.md` to describe the new contract member(s).

### Compatibility constraint (material)

Per `AGENTS.md`: *"These are published packages. Changing a public interface or signature breaks downstream consumers. Prefer additive changes and virtual override points."*

`IReadOnlyRepository<E>` is public API. Adding an abstract member is a **source-breaking change for every downstream type that implements the interface by hand**. This is not hypothetical — the sibling consumer repository contains one:

- `C:\Code\portfoliomatic\src\api\Portfoliomatic.Application.Tests\Helpers\MockRepository.cs:139` — `public class MockReadOnlyRepository<T> : IReadOnlyRepository<T>`
- The same file, line 6 — `public class MockRepository<T> : IRepository<T>`

Mock-based consumers are affected differently, and the mechanism is **not** the one this document originally asserted. That earlier claim — that a default implementation would run and only an abstract member would leave mocks returning `null` — was a guess. `df.solution-architect` tested it against Moq 4.20.72 (finding F3) and disproved it:

**Moq intercepts default interface members — the DIM body does not run.** For a loose `Mock<IReadOnlyRepository<E>>` with no setup for the new member, Moq returns its own default value rather than invoking the default implementation. Adding a DIM therefore does *not*, by itself, protect mock-based consumers. What the declared return type is decides the outcome:

| Declared return | Unconfigured loose mock yields | Consequence |
| --- | --- | --- |
| `Task<List<E>>` | completed task, `Result == null` | `NullReferenceException` on the paged path |
| `Task<int>` | completed task, `Result == 0` | **silently wrong `TotalItems`** — no exception, undetectable |
| `Task<List<E>?>` | completed task, `Result == null` | usable as a "not handled" sentinel |
| `Task<int?>` | completed task, `Result == null` | usable as a "not handled" sentinel |

The `Task<int>` row is the serious one: a wrong-but-plausible `TotalItems` reaching a downstream test suite is worse than a throw, because nothing surfaces it.

This is why the contract returns nullable types. Moq's own default value then *coincides* with the "not handled" sentinel, so the unconfigured-double case is correct by construction rather than by asking consumers to remediate. One mechanism covers both that case and graceful degradation.

**Hand-written implementers are unaffected**: a type like `portfoliomatic`'s `MockReadOnlyRepository<T>` that implements the interface directly and does not override *does* run the DIM body and returns correct results. The Q-001 decision holds for that case, which is the one it was chosen to protect. `Mock { CallBase = true }` likewise runs the DIM correctly.

**Accepted residual risk**: a `MockBehavior.Strict` double of `IReadOnlyRepository<E>`/`IRepository<E>` throws `MockException` for an un-set-up member under *any* contract shape — no design choice can prevent it. The architect surveyed `portfoliomatic` and found zero affected call sites: its one strict mock is of an unrelated domain service, and no downstream test drives the paged `GetAllAsync` through a repository double. Current downstream impact is nil; it is documented rather than mitigated.

Aggravating factor: per `.docs/ci-cd.md:16`, packages are versioned `1.1.${{ github.run_number }}`. There is no major-version signal available to communicate a break, so a breaking change would reach consumers looking like a patch.

**Resolved (Q-001): the change must be additive and non-breaking.** The new member is added to `IReadOnlyRepository<E>` with a C# default interface implementation that falls back to the current synchronous `Count()`/`ToList()`; `ReadOnlyPostgresRepository` and `ReadOnlyMongoRepository` override it to go genuinely async. No downstream source change is required, no migration note or versioning change is in scope, and `portfoliomatic` does not need a coordinated update. The accepted, deliberate cost is that a downstream custom repository which does not override the default keeps blocking threads — it stays correct, just not faster.

A consequence of that decision, now settled: a default implementation body lives in `TStuff.Application.Abstractions`, which may not reference `TStuff.Application`, so `ExpressionHelper`'s pipeline is not reachable from it. This is one of the reasons shape A was rejected in favor of shape B.

### Out of scope

- The non-paged `Task<IQueryable<E>> GetAllAsync()` overload on `IReadOnlyService<E>`. It returns an unmaterialized queryable, so the blocking happens in caller code; changing it is a separate concern.
- Synchronous repository members (`GetById`, `GetByIds`) and all write paths.
- Eliminating the separate count round trip. The extra round trip is documented behavior (`.docs/querying.md`, "Caveats"); this spec makes it async, not fewer.
- The known CI/workflow drift listed in `AGENTS.md`.

## Risks / Dependencies

- **Silent slow path.** Resolved by Q-001 in favor of a default interface implementation, which removes the downstream-break risk but accepts a new one: a custom downstream repository that does not override the default keeps blocking threads, and nothing signals that. The fallback should be discoverable — document it in `.docs/data-access.md` so consumers with custom repositories know to override.
- **Unconfigured Moq doubles returning wrong data (F3).** The sharpest risk on this spec, and the one that shaped the contract. Mitigated by construction via the nullable sentinel; locked down by the dedicated `TStuff.Application.Tests` regression test. Do not "simplify" the contract to non-nullable returns later — that silently reintroduces a wrong `TotalItems` in downstream suites.
- **Default implementations and the layer boundary.** Resolved and absorbed into the design. The default body lives in `TStuff.Application.Abstractions`, which cannot reference `TStuff.Application`, so any fallback needing `ExpressionHelper` is inexpressible. This is a standing constraint on any future change to these members, not an open risk.
- **~~Mongo async LINQ surface~~ — RESOLVED, no research dispatch needed.** The architect verified experimentally against MongoDB.Driver 3.9.0 (finding F1) that `collection.AsQueryable()` returns `MongoQuery<,>` implementing `IAsyncCursorSource<E>`, and that the runtime type and provider survive the full `ApplySearchTerm`/`ApplyFiltering`/`ApplySorting`/`ApplyPaging` composition. In driver 3.x the async extensions bind on the bare `IQueryable<TSource>`. Residual: the Mongo provider tests must exercise a *composed* pipeline rather than a bare `AsQueryable()`, since that composed shape is what F1 guarantees.
- **~~Non-provider-backed queryables~~ — RESOLVED by design.** Downstream `IAuthorizer<UE>` implementations and service overrides can still return a queryable no provider can await; the type-test guard plus `null` sentinel now handles it without a 500. Retained as a test requirement, not an open risk.
- **A future provider forgetting the guard.** A new provider implementation that overrides the members without the type test would 500 on a re-composed queryable. Mitigated by documenting the guard as part of the contract in `.docs/data-access.md` and by the existing provider degradation tests serving as a template.
- **Test infrastructure cost.** Meaningful verification of the Mongo path needs Docker and the Postgres path needs a live Postgres on `localhost:5432` (`.docs/testing.md`). The fast, dependency-free suites (`TStuff.Application.Tests`) can only assert the contract and the fallback, not real async I/O.
- **Encryption ordering.** `PostProcessQueryResults` decryption must still run after materialization and before the response is built; `[Encrypted]` properties remain non-filterable/non-sortable (`.docs/data-access.md`).

## Acceptance Criteria

- [ ] `ReadOnlyService<E>.GetAllAsync(QueryParameters?)` performs its count and its materialization via awaited asynchronous repository calls whenever the repository supports them. **No *unconditional* synchronous materialization remains on the paged path**: against a provider-backed repository the path is fully awaited, and any `Count()`/`ToList()` is reachable only through the documented `null`-sentinel fallback. No `.Result` or `.Wait()` anywhere on the path.
- [ ] `UserEntityReadOnlyService<UE>.GetAllAsync(QueryParameters?)` does the same, and still applies `IAuthorizer<UE>.ApplyAuthorizationFilter` before the count.
- [ ] Neither method returns `Task.FromResult` over work that has already completed synchronously. Verified behaviorally — by a test proving the service awaited the repository member — not by inspecting the method body.
- [ ] `ReadOnlyPostgresRepository<E>` implements the new contract member(s) using EF Core's async extensions.
- [ ] `ReadOnlyMongoRepository<E>` implements the new contract member(s) using the MongoDB driver's async extensions.
- [ ] Query semantics are unchanged: for a fixed dataset and `QueryParameters`, the returned `QueryResponse<E>.Data` ordering and contents and the `Metadata` values (`Page`, `PageSize`, `TotalItems`, `TotalPages`) match the pre-change behavior exactly. Covered by tests.
- [ ] `TotalItems` is still computed before paging is applied.
- [ ] `[Encrypted]` properties are still decrypted after materialization; `EncryptionRoundTripTests` in both data test projects still pass.
- [ ] A paged query over an `IQueryable<E>` that is **not** backed by the provider's async infrastructure (e.g. a `List<E>.AsQueryable()` returned by a custom authorizer) returns correct results instead of throwing. Covered by a test in `TStuff.Application.Tests`.
- [ ] Both new members on `IReadOnlyRepository<E>` carry a C# default interface implementation that falls back to the existing synchronous `Count()`/`ToList()`. An existing downstream type that implements `IReadOnlyRepository<E>` by hand — e.g. `MockReadOnlyRepository<T>` in the sibling `portfoliomatic` repository — compiles against the new package with **no** source modification and continues to return correct results.
- [ ] An existing downstream `Mock<IReadOnlyRepository<E>>` / `Mock<IRepository<E>>` with no setup for the new members drives the paged read path without throwing **and returns a correct `TotalItems`** — not `0`. Covered by a dedicated test in `TStuff.Application.Tests` using a loose `new Mock<IReadOnlyRepository<E>>()` with only `GetAll()` configured, asserting `Data`, `TotalItems`, `Page`, `PageSize`, and `TotalPages`. This test fails against a non-nullable contract shape and is the regression guard for finding F3; it must not be deleted or weakened.
- [ ] Provider degradation is detected by a type test evaluated **before** any async extension call or connection use, so the degradation tests require no live database and no exception is thrown or caught on the fallback path.
- [ ] `ReadOnlyPostgresRepository<E>` and `ReadOnlyMongoRepository<E>` **override** the default rather than inheriting it, so the shipped providers take the genuinely async path. Covered by tests asserting the async path is used, not the fallback.
- [ ] `dotnet build TStuff.sln -c Release` from `Net/` completes with 0 errors and introduces no new nullable warnings.
- [ ] `dotnet test TStuff.Application.Tests/TStuff.Application.Tests.csproj -c Release` passes.
- [ ] Postgres and Mongo repository tests pass in an environment with their dependencies available; the actual output is reported, not assumed.
- [ ] `.docs/data-access.md` and `.docs/querying.md` describe the new repository contract member(s), no longer imply the paged read path is synchronous, and tell consumers with custom repositories that they must override the default implementation to get the async path.

## References

- `C:\Code\tstuff-infrastructure\Net\TStuff.Application\Services\ReadOnlyService.cs` — paged `GetAllAsync`, lines 28-68
- `C:\Code\tstuff-infrastructure\Net\TStuff.Application\Services\UserEntityReadOnlyService.cs` — paged `GetAllAsync`, lines 34-73
- `C:\Code\tstuff-infrastructure\Net\TStuff.Application.Abstractions\Data\Repositories\IReadOnlyRepository.cs` — the contract to extend
- `C:\Code\tstuff-infrastructure\Net\TStuff.Application.Abstractions\Data\Repositories\IRepository.cs`
- `C:\Code\tstuff-infrastructure\Net\TStuff.Infrastructure.Data.Postgres\Repositories\ReadOnlyPostgresRepository.cs`
- `C:\Code\tstuff-infrastructure\Net\TStuff.Infrastructure.Data.Mongo\Repositories\ReadOnlyMongoRepository.cs`
- `C:\Code\tstuff-infrastructure\Net\TStuff.Application\Extensions\ExpressionHelper.cs` — the `IQueryable` pipeline
- `C:\Code\tstuff-infrastructure\Net\TStuff.Presentation.WebApi\Controllers\ReadOnlyController.cs` — the `GET /` entry point
- `C:\Code\tstuff-infrastructure\.docs\architecture.md`, `.docs\data-access.md`, `.docs\querying.md`, `.docs\testing.md`, `.docs\ci-cd.md`
- `C:\Code\tstuff-infrastructure\AGENTS.md` — published-package constraint
- Downstream hand-written implementer: `C:\Code\portfoliomatic\src\api\Portfoliomatic.Application.Tests\Helpers\MockRepository.cs`
- `C:\Code\tstuff-infrastructure\.specs\async-paged-query-materialization\architecture.md` — contract shape, degradation guards, findings F1/F2/F3, implementation tasks T1-T10
- `C:\Code\tstuff-infrastructure\.specs\async-paged-query-materialization\questions.md` — Q-001, resolved
