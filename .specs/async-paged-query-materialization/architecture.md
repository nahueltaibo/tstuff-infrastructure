# Architecture: Async Paged Query Materialization

**Status**: Ready for Implementation
**Stage**: Architecture
**Created**: 2026-08-18
**Solution Architect**: GitHub Copilot
**Type**: Performance / contract change (additive)
**Primary Stack**: .NET 10, EF Core 9.0.2 + Npgsql 9.0.3, MongoDB.Driver 3.9.0, NUnit 4 + Moq 4.20.72
**Estimated Complexity**: Medium

## Overview

`ReadOnlyService<E>.GetAllAsync(QueryParameters?)` and `UserEntityReadOnlyService<UE>.GetAllAsync(QueryParameters?)` execute `query.Count()` and `query.ToList()` synchronously, blocking a thread pool thread per database round trip. The fix adds a narrow **async materialization escape hatch** to `IReadOnlyRepository<E>` — the only seam where the provider is known — and rewrites the two paged methods to await it.

Per the resolved Q-001, the new members are added with C# default interface implementations so no downstream implementer breaks.

The design is shaped by three facts I verified experimentally against the exact package versions this repo uses (see **Existing Codebase Findings**); the third one changes the contract signature relative to the naive reading of the requirements.

## Existing Codebase Findings

### Likely Modification Areas

| File | Change |
| --- | --- |
| `Net/TStuff.Application.Abstractions/Data/Repositories/IReadOnlyRepository.cs` | Add two default interface members |
| `Net/TStuff.Application/Services/BaseReadOnlyService.cs` | Add two shared protected helpers that own the async-or-sync decision |
| `Net/TStuff.Application/Services/ReadOnlyService.cs` (43, 49, 68) | Await the helpers; drop `Task.FromResult` |
| `Net/TStuff.Application/Services/UserEntityReadOnlyService.cs` (49, 54, 73) | Same; authorization ordering untouched |
| `Net/TStuff.Infrastructure.Data.Postgres/Repositories/ReadOnlyPostgresRepository.cs` | Override both members with EF Core async |
| `Net/TStuff.Infrastructure.Data.Mongo/Repositories/ReadOnlyMongoRepository.cs` | Override both members with driver async |
| `Net/TStuff.Application.Tests/Services/` | New contract + fallback + mock-double tests |
| `Net/TStuff.Infrastructure.Data.{Postgres,Mongo}.Tests/ReadOnly*RepositoryTests.cs` | Async-path and degradation tests |
| `.docs/data-access.md`, `.docs/querying.md`, `Net/TStuff.Infrastructure.Data.Postgres/README.md` | Doc updates |

### Relevant Existing Patterns

- `BaseReadOnlyService<E>` already exists as the shared, repository-free base of both services (`DeserializeFilters` / `DeserializeSort`). It is the natural home for the shared async-or-sync helper, avoiding duplicated logic across the two services.
- The `ExpressionHelper` pipeline (`QueriableExtensions`) composes **only standard `System.Linq.Queryable` operators** — `Where`, `Skip`, `Take`, and `OrderBy`/`ThenBy` invoked reflectively off `typeof(Queryable)`. It therefore preserves the underlying provider and never materializes. This is what makes shape B viable.
- Providers already pair a sync and an async member for every read (`GetById`/`GetByIdAsync`, `GetByIds`/`GetByIdsAsync`), so the new members match the file they live in.
- `PostProcessQueryResults` is already the post-materialization decryption hook and stays exactly where it is.

### Verified Facts (experiments run against the pinned package versions)

**F1 — MongoDB.Driver 3.9.0 async LINQ binds through the whole pipeline.** This settles the open item the requirements flagged for possible `df.researcher` dispatch; **no research dispatch is needed**.

- `collection.AsQueryable()` returns `MongoDB.Driver.Linq.Linq3Implementation.MongoQuery<TDocument, TOutput>`, which implements `IAsyncCursorSource<E>`.
- After `Where` (built expression), reflective `OrderBy`, and `Skip`/`Take` — i.e. the exact composition `ApplySearchTerm` → `ApplyFiltering` → `ApplySorting` → `ApplyPaging` performs — the runtime type is **still** `MongoQuery<,>` and **still** `IAsyncCursorSource<E>`. Provider stays `MongoQueryProvider<E>`.
- In driver 3.x, `MongoQueryable.ToListAsync` / `CountAsync` / `LongCountAsync` / `AnyAsync` are extension methods on `IQueryable<TSource>` (there is no `IMongoQueryable` to preserve), so they bind at compile time on the bare `IQueryable<E>` the pipeline yields, and executed successfully end to end against a composed pipeline.
- On a non-Mongo queryable they throw **`System.ArgumentException`** ("The source argument must be a MongoDB IQueryable."), **not** `InvalidOperationException`. Exception-based degradation detection would therefore have been wrong for Mongo; the design uses a type test instead.

**F2 — EF Core 9.0.2 degradation detection.** `dbSet.AsNoTracking()` composed through the same pipeline keeps `EntityQueryProvider` (an `IAsyncQueryProvider`) and keeps implementing `IAsyncEnumerable<E>`. A `List<E>.AsQueryable()` has neither. EF's two extensions guard on **different** conditions: `ToListAsync` requires `source is IAsyncEnumerable<T>`; `CountAsync` requires `source.Provider is IAsyncQueryProvider`. Both throw `InvalidOperationException` when unmet. Referencing `Microsoft.EntityFrameworkCore.Query.IAsyncQueryProvider` compiles with **0 warnings** (no `EF1001`) under EF 9.0.2, so the precise check is available warning-free. *(Corrected 2026-08-18 during architecture validation: this paragraph and the two sketches below originally named `Microsoft.EntityFrameworkCore.Query.Internal.IAsyncQueryProvider`, which is the EF Core 2.x location and does not exist in 9.0.2 — copying it produces `CS0246`. The probe behind this finding used the correct `Microsoft.EntityFrameworkCore.Query` namespace, so the finding itself always held; only the transcription was wrong.)*

**F3 — Moq intercepts default interface members; this invalidates part of the Q-001 premise.** With Moq 4.20.72 and a loose `Mock<IReadOnlyRepository<E>>` that has no setup for the new member, the DIM body **does not run**. Moq returns its default value:

| Declared return | Unconfigured loose mock yields | Consequence for the service |
| --- | --- | --- |
| `Task<List<E>>` | completed task, `Result == null` | `NullReferenceException` on the paged path |
| `Task<int>` | completed task, `Result == 0` | silently wrong `TotalItems`, undetectable |
| `Task<List<E>?>` | completed task, `Result == null` | **usable as a "not handled" sentinel** |
| `Task<int?>` | completed task, `Result == null` | **usable as a "not handled" sentinel** |

A **hand-written** implementer that does not override (e.g. `MockReadOnlyRepository<T>` in `portfoliomatic`) *does* run the DIM and returns correct results — Q-001 holds for that case. `Mock { CallBase = true }` also runs the DIM correctly. A `MockBehavior.Strict` mock throws `MockException` regardless of the chosen shape; no contract shape can prevent that.

Consequence: to satisfy the acceptance criterion "an existing downstream `Mock<IReadOnlyRepository<E>>` with no setup does not throw at runtime on the paged read path", **the new members must return nullable types and `null` must mean "not materialized — caller, do it synchronously"**. That single sentinel then serves both the uninitialized-double case and the graceful-degradation case, which is why the design below has no separate mechanism for each.

### Constraints and Hazards

- `TStuff.Application.Abstractions` references only `TStuff.Domain`. A DIM body can use `System.Linq` and nothing else — `ExpressionHelper` lives in `TStuff.Application` and is unreachable.
- `TStuff.Application` references no provider package, so `CountAsync`/`ToListAsync` are invisible there. Confirmed in both `.csproj` files.
- Published packages versioned `1.1.${run_number}` — no major-version signal, so nothing may become source-breaking.
- `MockBehavior.Strict` doubles of `IReadOnlyRepository<E>`/`IRepository<E>` remain a residual break for any consumer that has one. Surveyed `portfoliomatic`: it has exactly one strict mock and it is of an unrelated domain service, and **no** downstream test drives the paged `GetAllAsync` through a repository double. Current downstream impact is nil.

## Constraints

- **Runtime / Hosting**: N/A — library set, no host.
- **Data / Persistence**: No schema change, no migration. Query semantics must be byte-identical; the separate count round trip stays (out of scope to remove).
- **Integration**: `IReadOnlyRepository<E>` is public API of a published package. Additive-only, DIM-backed.
- **Security / Compliance**: `IAuthorizer<UE>.ApplyAuthorizationFilter` must still compose into the queryable **before** the count. Moving materialization into the repository must not let an unauthorized queryable reach the database — shape B keeps the composition in the service, so the authorized queryable is the one handed to the repository.
- **Observability**: None available in this repo (no logging abstraction on this path). No change.
- **Migration / Rollback**: Revert is a code revert; no data migration, no state.

## Proposed Design

### Decision 1 — Contract shape: **B, the narrow materialization pair** (with nullable sentinel returns)

```csharp
// TStuff.Application.Abstractions/Data/Repositories/IReadOnlyRepository.cs
public interface IReadOnlyRepository<E> where E : Entity
{
    // ... existing members unchanged ...

    /// <summary>
    /// Counts <paramref name="query"/> asynchronously.
    /// Returns <c>null</c> when this repository cannot execute the query asynchronously —
    /// the caller must then fall back to the synchronous path.
    /// </summary>
    Task<int?> TryCountAsync(IQueryable<E> query, CancellationToken cancellationToken = default)
        => Task.FromResult<int?>(query.Count());

    /// <summary>
    /// Materializes <paramref name="query"/> asynchronously.
    /// Returns <c>null</c> when this repository cannot execute the query asynchronously.
    /// </summary>
    Task<List<E>?> TryMaterializeAsync(IQueryable<E> query, CancellationToken cancellationToken = default)
        => Task.FromResult<List<E>?>(query.ToList());
}
```

**Why B over A.**

1. **Layering.** Shape A's fallback body (`Task<QueryResponse<E>> QueryAsync(QueryParameters)`) needs the filter/sort/page pipeline, which lives in `TStuff.Application` and is unreachable from `TStuff.Application.Abstractions`. Under the Q-001 decision a DIM is mandatory, so shape A's DIM would have to either re-implement `ExpressionHelper` inside Abstractions or throw — the first duplicates ~250 lines of expression-tree code across a layer boundary, the second breaks every non-overriding implementer at runtime. Neither is acceptable.
2. **Duplication.** Shape A moves search/filter/sort/page into each provider. Two copies today, one per future provider, each able to drift from the `[QuickSearchable]`/filter/sort semantics documented in `.docs/querying.md`. Shape B keeps exactly one copy of the pipeline where it already is, and the entire per-provider surface is two four-line methods.
3. **Authorization safety.** With shape A the repository builds the query, so `IAuthorizer<UE>` composition would have to be threaded into the repository or applied afterwards — a security-relevant restructuring for no benefit. Shape B leaves `UserEntityReadOnlyService`'s authorize-then-count order untouched.
4. **Blast radius.** Shape B changes no query semantics at all; the expression tree handed to the database is constructed by the same code as today. Shape A rewrites the query construction path, which is the part the acceptance criteria demand be bit-identical.

Shape A's only advantage — the option of collapsing count and page into one round trip — is explicitly out of scope.

**Why nullable returns rather than the plain `Task<List<E>>` / `Task<int>` the requirements sketch.** See F3. A non-nullable pair silently breaks unconfigured Moq doubles (null list → `NullReferenceException`; `0` count → wrong `TotalItems`), which contradicts an acceptance criterion. Nullable returns make Moq's own default value coincide with "not handled", so the mock case is correct *by construction* rather than by downstream remediation. The same sentinel expresses graceful degradation, so there is one mechanism, not two.

**Why the DIM body still does the synchronous work** instead of just returning `null`: a hand-written implementer that inherits the DIM gets correct results even if a consumer calls the member directly, and it satisfies the acceptance criterion literally ("falls back to the existing synchronous `Count()`/`ToList()`"). The service-side `null` guard is defence in depth for doubles, not the primary fallback.

`CancellationToken` is included now, defaulted, because adding a parameter later would be a binary-breaking change to a published interface. Services pass `default` for now; no caller-facing change.

### Decision 2 — Graceful degradation: type test, never exception-driven

Each provider tests the queryable **before** calling the async extension and returns `null` when the test fails. Exception-based detection is rejected: F1 shows Mongo throws `ArgumentException` while EF throws `InvalidOperationException`, and catching either broadly would swallow genuine query-translation failures.

```csharp
// ReadOnlyPostgresRepository<E>  — using Microsoft.EntityFrameworkCore;
//                                  using Microsoft.EntityFrameworkCore.Query;        // IAsyncQueryProvider (public; NOT .Query.Internal)
public async Task<int?> TryCountAsync(IQueryable<E> query, CancellationToken cancellationToken = default)
{
    if (!IsAsyncCapable(query)) return null;
    return await query.CountAsync(cancellationToken);
}

public async Task<List<E>?> TryMaterializeAsync(IQueryable<E> query, CancellationToken cancellationToken = default)
{
    if (!IsAsyncCapable(query)) return null;
    return await query.ToListAsync(cancellationToken);
}

// both EF guards checked together — ToListAsync requires IAsyncEnumerable<E>,
// CountAsync requires an IAsyncQueryProvider (F2)
private static bool IsAsyncCapable(IQueryable<E> query)
    => query is IAsyncEnumerable<E> && query.Provider is IAsyncQueryProvider;
```

```csharp
// ReadOnlyMongoRepository<E>  — using MongoDB.Driver; using MongoDB.Driver.Linq;
public async Task<int?> TryCountAsync(IQueryable<E> query, CancellationToken cancellationToken = default)
{
    if (query is not IAsyncCursorSource<E>) return null;
    return await query.CountAsync(cancellationToken);
}

public async Task<List<E>?> TryMaterializeAsync(IQueryable<E> query, CancellationToken cancellationToken = default)
{
    if (query is not IAsyncCursorSource<E>) return null;
    return await query.ToListAsync(cancellationToken);
}
```

Both guards are pure type tests: no I/O, no allocation, no exception cost, and they run before any connection is touched — so the degradation tests do not need a live database.

If `Microsoft.EntityFrameworkCore.Query.IAsyncQueryProvider` ever starts producing `EF1001` on an EF upgrade, drop that half of the conjunction and keep `query is IAsyncEnumerable<E>`; it is the load-bearing check.

### Decision 3 — The service owns the async-or-sync choice, once

Shared helpers on the existing `BaseReadOnlyService<E>`, so both services use identical logic:

```csharp
// BaseReadOnlyService<E>
protected static async Task<int> CountAsync(IReadOnlyRepository<E> repository, IQueryable<E> query, CancellationToken cancellationToken = default)
{
    var pending = repository.TryCountAsync(query, cancellationToken);
    var result = pending is null ? null : await pending;
    return result ?? query.Count();
}

protected static async Task<List<E>> MaterializeAsync(IReadOnlyRepository<E> repository, IQueryable<E> query, CancellationToken cancellationToken = default)
{
    var pending = repository.TryMaterializeAsync(query, cancellationToken);
    var result = pending is null ? null : await pending;
    return result ?? query.ToList();
}
```

The defaulted `CancellationToken` on both helpers was added during review and is **adopted into this design** (see Architecture Validation, deviation 2): these are new `protected` members on a published, subclassable base class, so the same binary-compatibility rationale that put the token on `IReadOnlyRepository<E>` applies verbatim. The original sketch omitted it, which was inconsistent with this document's own Assumptions section.

The `pending is null` check guards against test doubles from frameworks that return a null `Task` rather than a completed one (Moq returns a completed task, but this is the cheap insurance that keeps the contract honest for NSubstitute/FakeItEasy users). Write both helpers null-clean — no new nullable warnings.

Count stays `int` to preserve today's exact behaviour; `LongCountAsync` is deliberately not used.

### Boundaries

- **Abstractions** declares the capability and a correct-but-synchronous default. No provider knowledge, no `ExpressionHelper`.
- **Application** owns the pipeline, ordering, authorization, metadata, and the async-or-sync decision. No provider knowledge.
- **Infrastructure** owns provider detection and the async call. No pipeline knowledge.

### Key Tradeoffs

- A nullable `int?`/`List<E>?` return is slightly unusual for a repository member; documented in XML docs and `.docs/data-access.md`. Bought: correctness under uninitialized test doubles and a single degradation mechanism.
- A downstream custom repository that never overrides keeps blocking threads, silently. Accepted by Q-001; mitigated by documentation only.
- The count round trip remains separate. Out of scope.

## Architecture Diagram

```mermaid
flowchart TD
    C["ReadOnlyController&lt;E&gt;<br/>GET /"] --> S

    subgraph APP["TStuff.Application"]
        S["ReadOnlyService&lt;E&gt; /<br/>UserEntityReadOnlyService&lt;UE&gt;<br/>GetAllAsync(QueryParameters)"]
        EH["ExpressionHelper<br/>search / filter / sort / page"]
        B["BaseReadOnlyService&lt;E&gt;<br/>CountAsync / MaterializeAsync<br/>null ⇒ sync fallback"]
        S --> EH
        S --> B
    end

    subgraph ABS["TStuff.Application.Abstractions"]
        I["IReadOnlyRepository&lt;E&gt;<br/>TryCountAsync / TryMaterializeAsync<br/><i>default impl: sync Count() / ToList()</i>"]
    end

    B -->|"IQueryable&lt;E&gt;"| I

    subgraph INF["TStuff.Infrastructure"]
        PG["ReadOnlyPostgresRepository&lt;E&gt;<br/>guard: IAsyncEnumerable + IAsyncQueryProvider<br/>EF CountAsync / ToListAsync"]
        MG["ReadOnlyMongoRepository&lt;E&gt;<br/>guard: IAsyncCursorSource&lt;E&gt;<br/>MongoQueryable CountAsync / ToListAsync"]
    end

    I -.->|overrides| PG
    I -.->|overrides| MG
    PG --> DB[("PostgreSQL")]
    MG --> MDB[("MongoDB")]
```

## Data and Control Flow

Pipeline order is unchanged from `.docs/querying.md`; only steps 4 and 6 change from blocking to awaited.

```mermaid
sequenceDiagram
    participant Svc as ReadOnlyService / UserEntityReadOnlyService
    participant Auth as IAuthorizer&lt;UE&gt; (UserEntity only)
    participant EH as ExpressionHelper
    participant Repo as IReadOnlyRepository&lt;E&gt;
    participant DB as Provider

    Svc->>Repo: GetAll()  →  IQueryable&lt;E&gt;
    opt UserEntity
        Svc->>Auth: ApplyAuthorizationFilter(query)
    end
    Svc->>EH: ApplySearchTerm → ApplyFiltering → ApplySorting
    Svc->>Repo: TryCountAsync(query)
    alt provider-backed
        Repo->>DB: await CountAsync
        DB-->>Svc: totalCount
    else not provider-backed / unconfigured double
        Repo-->>Svc: null
        Svc->>Svc: query.Count() (sync fallback)
    end
    Svc->>EH: ApplyPaging(page, pageSize)
    Svc->>Repo: TryMaterializeAsync(query)
    alt provider-backed
        Repo->>DB: await ToListAsync
        DB-->>Svc: List&lt;E&gt;
    else not provider-backed / unconfigured double
        Repo-->>Svc: null
        Svc->>Svc: query.ToList() (sync fallback)
    end
    Svc->>Repo: PostProcessQueryResults(data)  [decrypt]
    Svc-->>Svc: build QueryResponse (TotalItems from pre-paging count)
```

Invariants preserved: authorization composes before the count; the count precedes paging; decryption runs after materialization and before the response is built; `[Encrypted]` properties stay non-filterable/non-sortable.

## Design Dependencies

- **Needs Design**: No — no user-facing surface changes; response shape and status codes are identical.
- **Design Inputs Needed**: None
- **Implementation Can Start Before Design**: Yes

## Implementation Tasks

- [ ] **T1** — Add `TryCountAsync` and `TryMaterializeAsync` to `IReadOnlyRepository<E>` as default interface members with synchronous bodies, optional `CancellationToken`, and XML docs stating that `null` means "not materialized asynchronously — use the synchronous path" and that custom repositories should override for the async path.
- [ ] **T2** — Add the `CountAsync` / `MaterializeAsync` protected static helpers to `BaseReadOnlyService<E>`, including the null-`Task` and null-result guards. Null-clean, no new nullable warnings.
- [ ] **T3** — Rewrite `ReadOnlyService<E>.GetAllAsync(QueryParameters?)` to `await CountAsync(repository, query)` and `await MaterializeAsync(repository, query)`; delete the `Task.FromResult` wrapper. Do not touch the non-paged overload's semantics beyond leaving it as is.
- [ ] **T4** — Same for `UserEntityReadOnlyService<UE>.GetAllAsync(QueryParameters?)`, keeping `ApplyAuthorizationFilter` before the count and leaving the `ProcessQueryResults` call site unchanged.
- [ ] **T5** — Override both members in `ReadOnlyPostgresRepository<E>` with the `IAsyncEnumerable<E> && IAsyncQueryProvider` guard and EF Core's async extensions.
- [ ] **T6** — Override both members in `ReadOnlyMongoRepository<E>` with the `IAsyncCursorSource<E>` guard and `MongoQueryable`'s async extensions.
- [ ] **T7** — `TStuff.Application.Tests`: contract and fallback tests (see Verification Strategy). These are the gating tests since they need no external dependency.
- [ ] **T8** — `TStuff.Infrastructure.Data.Postgres.Tests` and `TStuff.Infrastructure.Data.Mongo.Tests`: async-path-taken and degradation tests.
- [ ] **T9** — Docs: `.docs/data-access.md` (new contract members, the `null` protocol, "override these in a custom repository or your reads stay blocking"), `.docs/querying.md` (pipeline steps 4/6 now async; keep the separate-count caveat, drop any implication that the read path is synchronous), `Net/TStuff.Infrastructure.Data.Postgres/README.md`. `AGENTS.md` needs no change.
- [ ] **T10** — Build `dotnet build TStuff.sln -c Release` from `Net/`; run `TStuff.Application.Tests`; run the provider suites if Docker/Postgres are available and report the actual result either way.

## Verification Strategy

- **Static validation**: `dotnet build TStuff.sln -c Release` from `Net/` — 0 errors, no new warnings. Specifically confirm no `EF1001` from the `IAsyncQueryProvider` reference and no new `CS86xx` nullable warnings from the new null-handling code.
- **Unit — `TStuff.Application.Tests` (no external dependency; this is the gate)**:
  1. **Default-implementation fallback**: a hand-written fake repository that does **not** override either member (mirroring `portfoliomatic`'s `MockReadOnlyRepository<T>`) drives the paged path and returns correct `Data` and `Metadata`.
  2. **Unconfigured Moq double** (the F3 regression): `new Mock<IReadOnlyRepository<E>>()` with only `GetAll()` set up drives the paged path without throwing and returns correct `Data`, `TotalItems`, `Page`, `PageSize`, `TotalPages`. This test would fail against a non-nullable contract shape and is the reason for the nullable design — keep it.
  3. **Async path used when available**: a fake repository returning a non-null value from both members proves the service consumes them and does not re-execute the queryable.
  4. **Explicit degradation**: a fake repository returning `null` from both members produces correct results via the sync fallback.
  5. **Non-provider-backed queryable via authorizer**: a `UserEntityReadOnlyService<UE>` whose `IAuthorizer<UE>.ApplyAuthorizationFilter` returns `List<UE>.AsQueryable()` returns results rather than throwing (mirrors the real 500 risk).
  6. **Semantic parity**: for a fixed dataset and a matrix of `QueryParameters` (search term, filter, multi-key sort, paging), assert exact `Data` ordering/content and all four `Metadata` values, plus `TotalItems` computed pre-paging. Extend the existing `CrudServiceTests` / `UserEntityServiceTests` fixtures rather than starting new ones.
  7. **No `Task.FromResult` over completed work**: assert behaviourally by (3) — a test asserting the service awaited the repository member — not by reflection over the method body.
- **Integration / Contract — `TStuff.Infrastructure.Data.Postgres.Tests` (needs Postgres on `localhost:5432`)**: `TryCountAsync`/`TryMaterializeAsync` over a real `GetAll()` pipeline return non-null and match the sync result; over `new List<E>().AsQueryable()` return `null` (this half needs no server — the guard precedes I/O); `EncryptionRoundTripTests` still pass.
- **Integration / Contract — `TStuff.Infrastructure.Data.Mongo.Tests` (needs Docker)**: the same three assertions, over a pipeline composed through `ApplySearchTerm`/`ApplyFiltering`/`ApplySorting`/`ApplyPaging` rather than a bare `AsQueryable()`, since F1's guarantee is specifically about the composed shape; `EncryptionRoundTripTests` still pass.
- **E2E / Manual**: None — this repo ships libraries and has no host (`.docs/testing.md`).
- **Performance**: No benchmark harness exists here and none is in scope. The performance claim is verified structurally: the async path is proven taken by the provider tests, and no `Count()`/`ToList()`/`.Result`/`.Wait()` remains on the paged path.
- **Security**: Covered by test (5) plus an assertion that `ApplyAuthorizationFilter` is invoked before the count on `UserEntityReadOnlyService`.
- **Migration**: N/A. Cross-repo compatibility is verified by building `portfoliomatic` against the updated packages if the orchestrator wants that confirmation; `MockReadOnlyRepository<T>` requires no source change (F3, hand-written case).

**Environment gating is explicit**: if Docker or Postgres is unavailable, report the provider suites as *not run* with the reason. Do not infer a pass, and do not mark this spec verified on the `TStuff.Application.Tests` result alone — that suite cannot exercise real async I/O.

## Risks and Mitigations

- **Unconfigured Moq doubles silently corrupt downstream results (F3)**: mitigated by construction via the nullable sentinel; locked down by Application test (2).
- **`MockBehavior.Strict` doubles of `IReadOnlyRepository<E>` throw `MockException`**: unavoidable under any contract shape. Survey shows zero affected call sites in `portfoliomatic` today. Accepted residual; mention in `.docs/data-access.md` alongside the override guidance.
- **A future provider forgets the guard and 500s on a re-composed queryable**: mitigated by making the guard part of the documented contract in `.docs/data-access.md` and by the degradation test in each provider suite serving as the template.
- **EF marks `IAsyncQueryProvider` as `EF1001` in a later version**: drop it from the conjunction and keep `query is IAsyncEnumerable<E>`. Noted inline in Decision 2.
- **Silent slow path for non-overriding custom repositories**: accepted by Q-001. Mitigated only by documentation (T9).
- **Encryption ordering regression**: `PostProcessQueryResults` call sites are untouched; `EncryptionRoundTripTests` in both provider suites gate it.
- **Provider suites cannot run in this environment**: report actual status; do not claim a pass.

## Pending Questions

None.

## Assumptions

- Cancellation tokens are added to the new members now, defaulted, and passed as `default` by the services. Rationale: adding a parameter to a published interface later is binary-breaking, and there is no major-version signal. No caller-facing behaviour change.
- `int?` (not `long?`) preserves today's exact `Count()` semantics; switching to `LongCountAsync` is out of scope.
- Only `Net/TStuff.Infrastructure.Data.Postgres/README.md` documents the repository contract at README level; the other packages have no README to update.

## Architecture Validation

**Validated**: 2026-08-18 (post-QA pass, uncommitted working tree on `feature/async-paged-query-materialization`)

- **Validation Result**: **Pass**

The implementation matches the intended architecture. I read the working-tree diff rather than relying on the
work log: the contract carries both nullable-sentinel members with defaulted tokens over a synchronous default
body (Decision 1); both providers guard with a pre-I/O type test and never by catching (Decision 2);
`BaseReadOnlyService<E>` owns the async-or-sync choice once, including the null-`Task` guard, and both services
route through it (Decision 3). Layering holds — `TStuff.Application.Abstractions` still references only
`TStuff.Domain`, and `TStuff.Application` still references no provider package. Every invariant the design
exists to protect is intact in the diff: authorization composes before the count, the count precedes paging,
`PostProcessQueryResults` runs after materialization, the count stays `int`, and the only surviving
`Task.FromResult` is on the explicitly out-of-scope non-paged overload.

### Observed Deviations

**D1 — EF `IAsyncQueryProvider` namespace: my error, correctly fixed in code, now corrected in this document.**
Decision 2 named `Microsoft.EntityFrameworkCore.Query.Internal.IAsyncQueryProvider` in three places. That is the
EF Core 2.x location; it does not exist in 9.0.2 and yields `CS0246`. The shipped code uses the correct public
`Microsoft.EntityFrameworkCore.Query.IAsyncQueryProvider`. I re-verified this independently by reflection over
the pinned assembly rather than accepting three prior stages' agreement: `Query.Internal.IAsyncQueryProvider`
resolves to nothing, while `Query.IAsyncQueryProvider` is present, `IsPublic` and `IsVisible`. The F2
*conclusion* was never at risk — the Stage 3 probe that produced it compiled against the correct namespace with
0 warnings, so the finding always held and only the transcription into this document was wrong. All three
occurrences are corrected, along with the `using` in the Decision 2 sketch, so a future provider author copying
from here will not repeat it. **Ruling: accepted — the code was right and this document was wrong.**

**D2 — `CancellationToken` added to the two `BaseReadOnlyService<E>` helpers. Adopted into the design.**
Consistent with intent, and the reviewer applied my own rule more consistently than my sketch did: the
Assumptions section justifies the defaulted token on `IReadOnlyRepository<E>` because adding a parameter to a
published surface later is binary-breaking with no major-version signal available. New `protected` members on a
published, subclassable base class are the same kind of surface. Omitting it from Decision 3 was an internal
inconsistency in this document, not a deliberate boundary. The Decision 3 sketch now matches what shipped.
**Ruling: accepted, and the design is amended to match.**

**D3 — Extra test pinning that a re-declared `IRepository<E>` still resolves to the inherited override
(`WriteRepository_InheritsTheAsyncOverrides`, Postgres + Mongo). Belongs.** Not scope creep — it closes a gap in
*this document's* verification strategy. The whole design rests on providers overriding the default rather than
inheriting it, and C# interface re-declaration re-maps members, so that resolution is a real mechanism that
could silently regress. The test is well constructed: it drives a foreign queryable through the write
repository typed as `IReadOnlyRepository<E>` and asserts the `null` sentinel, which separates the two outcomes
precisely — the override returns `null` there, whereas the default body would return a non-null result. The
Mongo counterpart is correct to add, since the risk is identical on both providers and matches the real
downstream shape (`class X : MongoRepository<E>, ICustom where ICustom : IRepository<E>`). QA's mutation —
renaming the Postgres overrides so the class silently inherits the default — failing 3 tests confirms the
criterion is genuinely pinned rather than merely asserted. **Ruling: accepted, in scope.**

No other deviation found: no unplanned production behavior, no layering violation, no scope creep.

### Required Rework

**None. Nothing blocks this from shipping.**

Assessment of QA's seven advisory gaps — none is architectural drift:

| # | Gap | Verdict |
| --- | --- | --- |
| 1 | Multi-key sort uncovered | **Accept + ticket.** A real gap against the parity matrix in this document's Verification Strategy, and my under-specification: I named multi-key sort without noting that `ApplySorting` is untouched by this change. The same expression tree reaches the provider before and after, so the pre/post risk is nil. The underlying `OrderBy`/`ThenBy` concern is a pre-existing repo-wide gap that this change neither creates nor widens. |
| 2 | Filter coverage one operation deep | **Accept + ticket**, same reasoning — `ApplyFiltering` is untouched — and partly blocked by the agreed out-of-scope `FilterValueConverter` defect. File it alongside that one. |
| 3 | Parity matrix is cross-path, not pre/post | **Accept; labelling only.** Cross-path parity is the right test for the failure mode this change actually introduces (the async path diverging from the sync path). The pre/post criterion is carried by the absolute-value assertions and by `PagedRead_CountsBeforePaging`, which QA's count-after-paging mutation killed 6 tests on. Together they are adequate; the test name oversells what it alone proves. |
| 4 | `TryCountAsync_OverProviderPipeline...` assertion message overclaims | **Accept; the one item worth folding in.** The finding is correct — `Is.Not.Null` passes under an inherited default too. It is not a coverage hole, since D3's tests and the mutation result pin the override. But a message claiming coverage that does not exist is a false-confidence defect: the same class of error that let my `.Internal` mistake ride through three stages unchallenged. If anything is folded in before commit, make it this re-wording plus the gap-3 rename. |
| 5 | Decryption unasserted on the async path | **Accept.** `ProcessQueryResults` is called unconditionally after materialization, on the single shared code path both branches converge into; it cannot run on one branch and not the other. `EncryptionRoundTripTests` pass in both provider suites. |
| 6 | `CancellationToken` surface untested | **Accept.** Deliberately inert forward-compatibility surface — no caller can supply a token today because the service signatures take none, so there is no observable behavior to verify. I confirmed by reading the diff that both helpers thread the token through rather than dropping it. A capture-the-token test is cheap insurance against a future refactor silently dropping it, but it guards a latent, not a live, defect. |
| 7 | No service-through-real-provider E2E | **Accept as designed.** Not a deviation: this document's Verification Strategy deliberately split the coverage — provider suites exercise the repository members against real infrastructure, Application tests exercise the service with fakes — precisely because the provider suites are environment-gated. The composition between the two is two `await` call sites. Correctly identified as the one uncrossed seam, and knowingly accepted. |

Recommended follow-up ticket (not blocking): multi-key sort and multi-operation filter parity coverage, filed
together with the agreed `FilterValueConverter` defect, since that defect is what blocks numeric-filter testing.

### Verification Evidence Reviewed

Build 0 errors / 42 warnings with a warning histogram byte-identical to the `a4ce17e` baseline, 0 `EF1001`;
`dotnet test TStuff.sln -c Release` 186 passed / 0 failed / 0 skipped with Postgres live on `localhost:5432`
and Docker running, so no suite was skipped or inferred. That satisfies the explicit environment-gating
condition in the Verification Strategy, which required the provider suites to actually run before this spec
could be called verified — the `TStuff.Application.Tests` result alone would not have been sufficient, and it
was not relied on alone. QA's six mutations were all caught, including the one that matters most
architecturally: renaming the provider overrides so the class silently inherits the synchronous default, which
is the exact failure mode this spec exists to prevent.
