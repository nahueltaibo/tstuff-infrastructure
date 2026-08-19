---
stage: done
status: complete
blocker: null
branch: feature/async-paged-query-materialization
---

# Work Log — Async Paged Query Materialization

## 2026-08-18 — df.product-owner — Plan

**Outcome**: Blocked
**Summary**: Triaged the raw request against `AGENTS.md` and `.docs/architecture.md`, `.docs/data-access.md`, `.docs/querying.md`, `.docs/ci-cd.md`. Confirmed the reported behavior in source: `ReadOnlyService.cs:43,49` and `UserEntityReadOnlyService.cs:49,54` both call `Count()` and `ToList()` synchronously and close with `Task.FromResult`. Confirmed the structural cause: `IReadOnlyRepository<E>.GetAll()` returns a bare `IQueryable<E>` and `TStuff.Application` may not reference provider-specific async extensions. Created `.specs/async-paged-query-materialization/` and wrote `requirements.md` with goal, scope, out-of-scope, risks, and 14 acceptance criteria. Kept the choice between the two proposed contract shapes (paged `QueryAsync` vs. narrow `ToListAsync`/`CountAsync` pair) as an architecture decision for `df.solution-architect` — the raw request delegates it explicitly. Raised Q-001 on the published-package compatibility posture, which is not an architecture detail and materially changes scope.
**Blockers**: Q-001 — whether the new async member on `IReadOnlyRepository<E>` must be non-breaking (default interface implementation, or a separate opt-in interface) or whether a breaking change is acceptable. Evidence that this is a live risk rather than a theoretical one: `C:\Code\portfoliomatic\src\api\Portfoliomatic.Application.Tests\Helpers\MockRepository.cs:139` implements `IReadOnlyRepository<T>` by hand, and packages ship as `1.1.${run_number}` with no major-version signal. Two acceptance criteria are marked **(Q-001)** and cannot be finalized until it is answered.
**Next**: Orchestrator to surface Q-001 to the user. Once answered, call `df.product-owner` back to resolve the question and finalize the two gated criteria, then route to `df.solution-architect`. A `df.researcher` dispatch may be warranted to confirm that the MongoDB driver's async LINQ extensions still bind after `ExpressionHelper`'s `ApplySearchTerm`/`ApplyFiltering`/`ApplySorting`/`ApplyPaging` compose over `collection.AsQueryable()` — the architect should request it if the code alone is inconclusive.
**Artifacts**: `C:\Code\tstuff-infrastructure\.specs\async-paged-query-materialization\requirements.md`, `C:\Code\tstuff-infrastructure\.specs\async-paged-query-materialization\questions.md`, `C:\Code\tstuff-infrastructure\.specs\async-paged-query-materialization\work-log.md`

## 2026-08-18 — df.product-owner — Plan

**Outcome**: Complete
**Summary**: Q-001 answered by the user: **Option 1, non-breaking default interface implementation** on `IReadOnlyRepository<E>`, falling back to synchronous `Count()`/`ToList()`, with the shipped Postgres and Mongo repositories overriding it. Marked Q-001 `Resolved` in `questions.md` with the answer and a `Resolved by` line. Replaced the two `(Q-001)`-gated acceptance criteria with three concrete additive-posture criteria: hand-written downstream implementers compile unmodified, unconfigured mocks do not throw on the paged path, and both shipped providers override rather than inherit the default. Rewrote the "Compatibility constraint" section from an open trade-off into the resolved decision, and swapped the "Breaking published API" risk for the two risks that survive the decision. Added a doc criterion requiring `.docs/data-access.md` to tell consumers with custom repositories that they must override to get the async path. No migration note or versioning work is in scope; `portfoliomatic` needs no coordinated update.

Left the contract-shape choice (paged `QueryAsync(QueryParameters)` vs. the narrow `ToListAsync`/`CountAsync` pair) open for `df.solution-architect` as intended. Recorded one consequence of the Q-001 answer that bears on it: a default implementation body lives in `TStuff.Application.Abstractions`, which may not reference `TStuff.Application`, so `ExpressionHelper`'s pipeline is unreachable from a fallback. Shape B falls back trivially; shape A's fallback would need that pipeline. Noted as a constraint for the architect to weigh, not as a decision.
**Blockers**: None
**Next**: Route to `df.solution-architect` for architecture. Two risks carried forward for the architect: (1) non-provider-backed `IQueryable<E>` — a downstream `IAuthorizer<UE>` or a service override can return a queryable EF Core cannot await, so the async path needs a graceful sync fallback rather than an `InvalidOperationException`; (2) Mongo async LINQ binding — confirm the driver's `ToListAsync`/`CountAsync` extensions still bind after `ApplySearchTerm`/`ApplyFiltering`/`ApplySorting`/`ApplyPaging` compose over `collection.AsQueryable()`. Dispatch `df.researcher` if the code alone is inconclusive on (2).
**Artifacts**: `C:\Code\tstuff-infrastructure\.specs\async-paged-query-materialization\requirements.md`, `C:\Code\tstuff-infrastructure\.specs\async-paged-query-materialization\questions.md`, `C:\Code\tstuff-infrastructure\.specs\async-paged-query-materialization\work-log.md`

## 2026-08-18 — df.product-owner — Plan (readiness confirmation)

**Outcome**: Complete
**Summary**: Read `architecture.md` (Complete, no pending questions) and reconciled `requirements.md` to it. Applied all three reconciliations; I agreed with each and had no disagreement to route back.

1. **Contract shape recorded as decided.** Scope no longer presents A/B as an open choice. It now states shape B — the narrow `TryCountAsync`/`TryMaterializeAsync` pair with nullable sentinel returns and a defaulted `CancellationToken` — with the reasoning for rejecting shape A (its DIM body needs `ExpressionHelper`, unreachable from Abstractions; it duplicates the pipeline per provider; it forces `IAuthorizer<UE>` composition into infrastructure).
2. **Corrected a premise I had asserted without evidence.** My Compatibility Constraint section claimed mocks fail because an unconfigured `Task`-returning member yields `null`. The architect tested Moq 4.20.72 (F3) and found Moq *intercepts default interface members* — the DIM body never runs for a loose mock — so adding a DIM does not by itself protect mock-based consumers. The section now carries the verified per-return-type table. The `Task<int>` row is the one that matters: it yields `0`, a silently wrong `TotalItems` with no exception, which is worse than a throw. This is the actual justification for the nullable returns: Moq's default coincides with the "not handled" sentinel, making the case correct by construction. Hand-written implementers do run the DIM, so Q-001 holds where it was aimed. Also folded in the `MockBehavior.Strict` residual — unavoidable under any shape, zero affected call sites in `portfoliomatic` today, documented not mitigated.
3. **Removed a self-contradiction in the acceptance criteria.** My first criterion banned `Count()`/`ToList()` outright on the paged path, which the architect's required `BaseReadOnlyService<E>` sync fallback necessarily violates — and that fallback is demanded by another of my own criteria. Reworded to prohibit *unconditional* synchronous materialization: fully awaited against a provider-backed repository, with sync calls reachable only via the documented `null`-sentinel fallback, and `.Result`/`.Wait()` banned outright.

Also: strengthened the mock criterion to assert a correct `TotalItems` rather than merely "does not throw" (the silent-wrong-count is the real hazard, and a no-throw assertion alone would pass against the broken shape); added a criterion that degradation detection is a pre-I/O type test; updated the Scope degradation bullet to note that exception-driven detection is wrong because Mongo throws `ArgumentException` where EF throws `InvalidOperationException`; marked the Mongo-binding and non-provider-backed-queryable risks RESOLVED (F1 settles the former experimentally against MongoDB.Driver 3.9.0 — **no `df.researcher` dispatch needed**); added the F3 Moq risk as the sharpest standing risk with a do-not-simplify warning; added `architecture.md` and `questions.md` to References.
**Blockers**: None
**Next**: Spec is ready for implementation. `stage: ready` is set. Implementation should follow `architecture.md` tasks T1-T10. Note the environment gate the architect set: the provider suites need Docker (Mongo) and Postgres on `localhost:5432`, and the spec must not be marked verified on `TStuff.Application.Tests` alone, since that suite cannot exercise real async I/O — report the provider suites as *not run* with a reason if unavailable.
**Artifacts**: `C:\Code\tstuff-infrastructure\.specs\async-paged-query-materialization\requirements.md`, `C:\Code\tstuff-infrastructure\.specs\async-paged-query-materialization\work-log.md`

## 2026-08-18 — df.git-expert — Git Startup

**Outcome**: Complete
**Summary**: Validated startup safety and established the work branch. Startup did not begin on the default branch: HEAD was `plan/async-paged-query-materialization` at `0b9c15f`, in sync with `origin`, worktree clean. That branch carries exactly one commit adding only the four `.specs/` planning artifacts (530 insertions, no source), and PR #136 is open against `main` from it — **not** a draft, so it is already in front of a human reviewer.

Decided **not** to continue implementation on the plan branch, and cut `feature/async-paged-query-materialization` from its tip instead. Three reasons. (1) PR #136's own body states it is "Planning artifacts only — no source changes ... meant to be reviewed before implementation starts"; pushing source into it would erase the review checkpoint the author declared and falsify the PR's title and body. (2) `tstuff-net-pr.yml` fires on `synchronize`, so every implementation push would re-trigger CI on a non-draft PR under active review, and the reviewer could no longer approve the plan on its own. (3) Repository convention is one single-purpose branch and one scoped PR per unit of work (`feature/`, `fix/`, `ci/`, `docs/` — see PRs #124-#131); `plan/` is scoped by name to planning, and a mixed 530-line docs + source diff is materially worse to review for a repo whose `AGENTS.md` stresses that these are published packages with downstream consumers.

Branched from the plan tip rather than from `main` so the spec artifacts and their history travel with the implementation. Consequence recorded for finalization: until #136 merges, the plan commit is an ancestor of this branch, so a PR targeting `main` would show the planning artifacts in its diff. At finalization, prefer merging #136 first, or open the implementation PR stacked on `plan/async-paged-query-materialization` as base (GitHub retargets it to `main` automatically when #136 merges). PR #136 was left untouched — its draft state is a human's call, not a Git-startup action.
**Blockers**: None
**Next**: Coordinator to route to the implementation stage on `feature/async-paged-query-materialization`, following `architecture.md` tasks T1-T10. Carry forward the architect's environment gate: the Postgres suite needs a live server on `localhost:5432` and the Mongo suite needs Docker; if unavailable, report them as *not run* rather than inferring a pass from `TStuff.Application.Tests`.
**Artifacts**: `C:\Code\tstuff-infrastructure\.specs\async-paged-query-materialization\work-log.md`

## 2026-08-18 — Software Engineer C# — Implementation

**Outcome**: Complete
**Summary**: Implemented T1-T10 from `architecture.md` on `feature/async-paged-query-materialization`. Added `TryCountAsync` / `TryMaterializeAsync` to `IReadOnlyRepository<E>` as default interface members with the nullable sentinel returns and defaulted `CancellationToken` (T1); added the `CountAsync` / `MaterializeAsync` protected static helpers to `BaseReadOnlyService<E>`, including the null-`Task` guard for doubles that return a null task rather than a completed one (T2); routed both paged `GetAllAsync(QueryParameters?)` overloads through them and dropped the `Task.FromResult` wrapper (T3, T4); overrode both members in `ReadOnlyPostgresRepository<E>` and `ReadOnlyMongoRepository<E>` behind their pre-I/O type guards (T5, T6); wrote the Application-layer contract tests and the provider-suite tests (T7, T8); updated the docs (T9); built and ran everything (T10).

Pipeline order, the pre-paging count, `PostProcessQueryResults` decryption placement, `IAuthorizer<UE>` composing before the count, and `int` (not `long`) counts are all unchanged. The only `Task.FromResult` left in `ReadOnlyService` is on the non-paged `GetAllAsync()` overload, which `requirements.md` puts out of scope.

**One correction to the architecture's code sketch**: `IAsyncQueryProvider` is `Microsoft.EntityFrameworkCore.Query.IAsyncQueryProvider` under EF Core 9.0.2, not `Microsoft.EntityFrameworkCore.Query.Internal` as Decision 2 wrote. The `.Internal` namespace does not resolve (CS0246). Verified by reflection over the pinned assembly: the type is public and in the non-internal namespace. The guard itself is unchanged and produces no EF1001 — the architect's F2 conclusion holds, only the using was wrong.

**Verified F3 independently** against Moq 4.20.72 and the new contract, because the nullable design rests on it. An unconfigured loose `Mock<IReadOnlyRepository<Doc>>` returns a *completed* task whose result is `null` for both members (so the sentinel fires and the service falls back); `Mock { CallBase = true }` and a hand-written non-overriding implementer both run the default body and return the correct `3`. Exactly as `architecture.md` records. The nullable returns must not be "simplified" to `Task<int>` / `Task<List<E>>`.

Three incidental findings while writing tests, none of which changed production code: `Queryable.OrderBy` casts the provider result to `IOrderedQueryable<T>`, so the test tracking-queryable had to implement it; `FilterValueConverter` cannot deserialize a numeric filter value (`typeToConvert` is `object`, so it throws and `DeserializeFilters` swallows it, yielding no filter) — pre-existing, out of scope, so the parity tests use string filters; and `ApplySearchTerm` calls `ToLower()` on `[QuickSearchable]` properties unguarded, which NREs in LINQ-to-objects when the property is null — also pre-existing, so test fixtures seed non-null values.

**Blockers**: None
**Next**: `df.doc-maintainer` for any doc work beyond the three files T9 named, then review/QA, then `df.git-expert` for finalization. Carry forward the git-startup note: PR #136 (planning artifacts) is still open, so an implementation PR to `main` should either wait for #136 to merge or be stacked on `plan/async-paged-query-materialization` as base.

**Build**: `dotnet build TStuff.sln -c Release --no-incremental` from `Net/` — **0 errors, 42 warnings**, byte-identical warning-code distribution to a clean-worktree build of HEAD before these changes (verified by diffing both build logs). **No EF1001** and **no new CS86xx**; no pre-existing nullable warnings were touched.

**Tests**: all suites run and green — the Postgres suite because a live server was available on `localhost:5432`, the Mongo suite because Docker (29.5.3) was available, so **nothing is reported as not-run**.

- `TStuff.Application.Tests` — Passed 83 / Failed 0 (baseline on a clean worktree of HEAD: 59, so +24 new)
- `TStuff.Infrastructure.Data.Postgres.Tests` — Passed 43 / Failed 0 (includes `EncryptionRoundTripTests`)
- `TStuff.Infrastructure.Data.Mongo.Tests` — Passed 32 / Failed 0 (includes `EncryptionRoundTripTests`; confirms F1 against a real container over the *composed* pipeline)
- `TStuff.Presentation.Tests` — Passed 10 / Failed 0
- `TStuff.Notifications.Smtp.Tests` — Passed 16 / Failed 0
- `dotnet test TStuff.sln -c Release` — 184 passed, 0 failed

Note for whoever runs the suite next: `dotnet test TStuff.Application.Tests` initially failed to *load* the test assembly (`Could not load file or assembly 'Microsoft.Extensions.DependencyModel, Version=8.0.0.2'`). That was stale `bin`/`obj` state in the working tree, not a code fault — a clean-worktree build of the same HEAD passed, and deleting `TStuff.Application.Tests/{bin,obj}` fixed it permanently. Not a test failure and not related to this change.

**Artifacts**: `Net/TStuff.Application.Abstractions/Data/Repositories/IReadOnlyRepository.cs`, `Net/TStuff.Application/Services/BaseReadOnlyService.cs`, `Net/TStuff.Application/Services/ReadOnlyService.cs`, `Net/TStuff.Application/Services/UserEntityReadOnlyService.cs`, `Net/TStuff.Infrastructure.Data.Postgres/Repositories/ReadOnlyPostgresRepository.cs`, `Net/TStuff.Infrastructure.Data.Mongo/Repositories/ReadOnlyMongoRepository.cs`, `Net/TStuff.Application.Tests/Services/AsyncQueryMaterializationTests.cs` (new), `Net/TStuff.Application.Tests/Helpers/FakeRepositories.cs` (new), `Net/TStuff.Application.Tests/Helpers/TrackingQueryable.cs` (new), `Net/TStuff.Application.Tests/Services/CrudServiceTests.cs`, `Net/TStuff.Application.Tests/Services/UserEntityServiceTests.cs`, `Net/TStuff.Infrastructure.Data.Postgres.Tests/ReadOnlyPostgresRepositoryTests.cs`, `Net/TStuff.Infrastructure.Data.Mongo.Tests/ReadOnlyMongoRepositoryTests.cs`, `.docs/data-access.md`, `.docs/querying.md`, `Net/TStuff.Infrastructure.Data.Postgres/README.md`

## 2026-08-18 — Code Reviewer — Review

**Outcome**: Complete
**Summary**: Reviewed the uncommitted working-tree diff against HEAD `a4ce17e` (637 insertions / 14 deletions, 16 files) for correctness of the async path, the degradation guards, async/thread-pool correctness, layering, published-package compatibility, test quality, and doc alignment. **Verdict: Approve with suggestions — no Critical or High findings.** All 17 acceptance criteria in `requirements.md` are met and T1-T10 are complete; the diff stays inside the spec's scope (the one out-of-plan addition, `WriteRepository_InheritsTheAsyncOverrides`, is justified, not creep).

Independently reproduced the engineer's reported state rather than trusting it. `dotnet build TStuff.sln -c Release -t:Rebuild` from `Net/`: **0 errors**; I diffed the full `CS`/`EF` warning set against a rebuild of a clean `git worktree` at `a4ce17e` and it is **identical, line for line** — no new nullable warnings, no `EF1001`. `dotnet test TStuff.sln -c Release`: **184 passed / 0 failed** (Application 83, Postgres 43, Mongo 32, Presentation 10, Smtp 16), with the Postgres suite hitting the live server on `localhost:5432` and the Mongo suite the running container — both genuinely executed, nothing inferred.

**Scrutiny item 1 — the EF `using` correction: confirmed correct.** Reflection over the pinned assembly shows `Microsoft.EntityFrameworkCore.Query.Internal.IAsyncQueryProvider` does **not exist** in EF Core 9.0.2 (the architecture's sketch would not compile) while `Microsoft.EntityFrameworkCore.Query.IAsyncQueryProvider` is present and **public**. I also proved the `EF1001` analyzer is live in this build by deliberately referencing a genuinely internal EF type in a scratch project and observing the warning fire — so "no EF1001" on the shipped guard is a meaningful result, not analyzer silence. The guard's semantics are unchanged from F2; only the namespace was wrong.

**Scrutiny item 2 — default-interface-member bypass: no bypass anywhere, verified by reflection, not by reasoning.** I dumped `GetInterfaceMap(typeof(IReadOnlyRepository<E>))` for `ReadOnlyMongoRepository<E>`, `MongoRepository<E>`, `ReadOnlyPostgresRepository<E>` and `PostgresRepository<E>`: all four map `TryCountAsync`/`TryMaterializeAsync` to the concrete provider override, never to the interface body. I extended the probe to the **real downstream shape** — `class X : MongoRepository<E>, ICustom` where `ICustom : IRepository<E>`, which is exactly what `portfoliomatic`'s `AccountMongoDbRepository` does — and that two-level re-declaration also resolves to the shipped override. The Mongo side carries the same risk as Postgres and is equally safe; it simply lacks the pinning test the Postgres side has (finding L1).

**Compatibility verified empirically, not assumed.** A hand-written implementer mirroring `MockReadOnlyRepository<T>` compiles unmodified and its interface map lands on the default body, returning correct results. I also confirmed F3 directly against Moq 4.20.72: `Task<int?>` → completed task, `null` (sentinel fires); `Task<int>` → completed task, **`0`**; `Task<List<E>>` → `null`; `CallBase = true` → runs the body. **The nullable contract is load-bearing and the F3 regression test genuinely fails against a non-nullable shape** — it asserts `TotalItems == 5`, which would be `0`. Surveyed `portfoliomatic`: no `MockBehavior.Strict` double of either repository interface, no member-name collisions with the new members, no subclass of the affected services.

**Findings (all non-blocking).** Medium: `BaseReadOnlyService.CountAsync`/`MaterializeAsync` (`BaseReadOnlyService.cs:16,32`) are new `protected` members on a published subclassable base class but take no `CancellationToken` — the spec's own rationale for adding the defaulted token to the interface members now ("binary-breaking to add later") applies verbatim to these two, and it is one keyword today. Low: no Mongo counterpart to `WriteRepository_InheritsTheAsyncOverrides` (`ReadOnlyPostgresRepositoryTests.cs:228`); the F3 test pins the outcome but not the mechanism (a one-line direct assertion that an unconfigured mock yields `null` would); an opt-in `Mock { DefaultValue = DefaultValue.Mock }` double returns a **non-null empty list** for `TryMaterializeAsync`, so the sentinel does not fire and `Data` comes back empty with a correct `TotalItems` — I confirmed this experimentally, it is absent from both repos today, and one sentence beside the strict-mock caveat at `.docs/data-access.md:50` closes it; the new provider members are not `virtual`, matching the surrounding file but not `.docs/conventions.md`; the README guard snippet (`README.md:416`) omits the `using Microsoft.EntityFrameworkCore.Query;` that is the very thing the architecture got wrong. Doc alignment: `architecture.md:130,166` still names the non-existent `Query.Internal` namespace and should be corrected so a future provider author does not copy it.

Confirmed preserved: pipeline order, count-before-paging, authorization composed before the count (pinned by an ordering assertion), `PostProcessQueryResults` after materialization, count stays `int`, no `.Result`/`.Wait()`/`GetAwaiter().GetResult()` anywhere on the path, and the only remaining `Task.FromResult` is the explicitly out-of-scope non-paged `GetAllAsync()` (`ReadOnlyService.cs:25`). No `ConfigureAwait` — zero occurrences repo-wide, so its absence is consistent and carries no deadlock risk under ASP.NET Core. Line endings, BOM and encoding are clean; no mojibake. Leaving the three pre-existing defects unfixed was the right call per `AGENTS.md`; the `FilterValueConverter` one deserves its own ticket, since it means numeric-filter parity is untested here.
**Blockers**: None
**Next**: Optionally address the Medium (add a defaulted `CancellationToken` to the two `BaseReadOnlyService` helpers) before finalization, since it gets more expensive after publication; the Low findings can be deferred or folded in. Then route to `df.git-expert` for commit and PR, carrying forward the git-startup note that PR #136 is still open, so the implementation PR should either wait for #136 to merge or be stacked on `plan/async-paged-query-materialization` as base.
**Artifacts**: `C:\Code\tstuff-infrastructure\.specs\async-paged-query-materialization\work-log.md` (review entry only — no source changed during review)

## 2026-08-18 — Software Engineer C# — Rework (review follow-up)

**Outcome**: Complete
**Summary**: Addressed the one Medium and four of the six Low findings from `df.code-reviewer`; left the three the coordinator marked do-not-change.

**Medium — `CancellationToken` on the `BaseReadOnlyService<E>` helpers.** Fixed. `CountAsync` and `MaterializeAsync` now take `CancellationToken cancellationToken = default` and thread it into `TryCountAsync` / `TryMaterializeAsync`. The reviewer is right that the rationale is identical to the one that put the defaulted token on `IReadOnlyRepository<E>`: these are new `protected` members on a published, subclassable base class, and adding a parameter later is binary-breaking with no major-version signal available under `1.1.${run_number}`. I had applied that reasoning to the interface and not to the base class, which was inconsistent. Both call sites in `ReadOnlyService` and `UserEntityReadOnlyService` still pass nothing, so behaviour is unchanged.

**L1 — Mongo counterpart of the write-repository inheritance test.** Added `WriteRepository_InheritsTheAsyncOverrides` to `ReadOnlyMongoRepositoryTests`, mirroring the Postgres one: `MongoRepository<TestEntity>` typed as `IReadOnlyRepository<TestEntity>`, foreign queryable, both members must return the `null` sentinel. A non-null here would mean the re-declared `IRepository<E>` re-mapped to the synchronous default body instead of the inherited override.

**L2 — pin the F3 mechanism, not just the outcome.** Added `UnconfiguredLooseMock_ReturnsTheNullSentinelRatherThanRunningTheDefaultBody`, which calls both members directly on an unconfigured loose mock and asserts `null`. The reviewer's point is a good one: the existing paged-read test asserts a correct `TotalItems`, and the fallback and the default body produce the same answer, so it would silently keep passing if a future Moq started honouring default interface members. The new test fails in that case and says why.

**L3 — `DefaultValue.Mock` hazard documented.** Added one sentence beside the strict-mock caveat in `.docs/data-access.md`: such a double returns a non-null empty list from `TryMaterializeAsync`, so the sentinel never fires and the paged read yields empty `Data` with a correct `TotalItems`. Documented rather than mitigated, consistent with the strict-mock treatment — the reviewer confirmed zero live usages in either repo.

**L5 — README snippet usings.** Added `using Microsoft.EntityFrameworkCore;` and `using Microsoft.EntityFrameworkCore.Query;` to the copy-paste guard example, each annotated with what it supplies. This is the exact detail `architecture.md` got wrong and that cost a build failure during implementation, so naming it in the snippet is worth the two lines.

**Not changed, as directed**: L4 (provider members stay non-`virtual` — matches the surrounding file per `AGENTS.md`, and adding `virtual` later is not binary-breaking); L6 (`architecture.md:130,166` still names the non-existent `Microsoft.EntityFrameworkCore.Query.Internal` namespace — spec artifact owned by `df.solution-architect`, which runs the architecture-validation stage next); and the three pre-existing defects. Recording the agreement on one of them: `FilterValueConverter` silently dropping numeric filter values deserves its own ticket, since it is the reason the parity matrix could only exercise string filters. No action taken here.

**Blockers**: None
**Next**: `df.solution-architect` for architecture validation, including the L6 namespace correction in `architecture.md`. Then `df.doc-maintainer`, then `df.git-expert` for finalization — carrying forward that PR #136 (planning artifacts) is still open, so the implementation PR should either wait for it to merge or stack on `plan/async-paged-query-materialization` as base.

**Build**: `dotnet build TStuff.sln -c Release --no-incremental` from `Net/` — **0 errors, 42 warnings**, warning-code distribution still byte-identical to the pre-change clean-worktree baseline. **0 EF1001**, no new nullable warnings.

**Tests**: `dotnet test TStuff.sln -c Release` — **186 passed, 0 failed** (up from 184; +1 from L2, +1 from L1). Postgres was live on `localhost:5432` and Docker was available, so again **no suite is reported as not-run**.

- `TStuff.Application.Tests` — 84 / 0
- `TStuff.Infrastructure.Data.Postgres.Tests` — 43 / 0
- `TStuff.Infrastructure.Data.Mongo.Tests` — 33 / 0
- `TStuff.Presentation.Tests` — 10 / 0
- `TStuff.Notifications.Smtp.Tests` — 16 / 0

Both new tests were also run individually by name and passed, so neither is silently unmatched by its fixture.

**Artifacts**: `Net/TStuff.Application/Services/BaseReadOnlyService.cs`, `Net/TStuff.Application.Tests/Services/AsyncQueryMaterializationTests.cs`, `Net/TStuff.Infrastructure.Data.Mongo.Tests/ReadOnlyMongoRepositoryTests.cs`, `.docs/data-access.md`, `Net/TStuff.Infrastructure.Data.Postgres/README.md`

## 2026-08-18 — Test Engineer — QA

**Outcome**: Complete
**Summary**: Validated the uncommitted working tree on `feature/async-paged-query-materialization` (14 modified + 3 new files, 750 insertions / 14 deletions) against the 17 acceptance criteria in `requirements.md`. Reproduced the prior stages' results independently and then went past them with mutation testing, because "186 green" says nothing about whether the tests would notice the bug this spec exists to prevent.

**Commands actually run** (all from `C:\Code\tstuff-infrastructure\Net` unless noted):

- `dotnet build TStuff.sln -c Release --no-incremental` → **0 errors, 42 warnings**. Built a detached `git worktree` at `a4ce17e` and rebuilt it the same way: **42 warnings, warning-code distribution identical** (`diff` of the sorted `warning CSxxxx/NUxxxx` histograms is empty). **0 occurrences of `EF1001`** in either log.
- `dotnet test TStuff.sln -c Release --no-build` → **186 passed, 0 failed, 0 skipped**. Application 84, Postgres 43, Mongo 33, Presentation 10, Smtp 16. Environment: dotnet 10.0.302, Docker 29.5.3 running, `tstuff-pg-tests` (postgres:16-alpine) live on `localhost:5432`, `mongo:8.0` container available for Testcontainers. **No suite was skipped or inferred.**

**Mutation testing** (in a throwaway `git worktree` with the working-tree patch + untracked test files applied; the real working tree was never modified and is byte-identical to how I found it):

| Mutation | Result |
| --- | --- |
| `BaseReadOnlyService.CountAsync`: `result ?? query.Count()` → `result ?? 0` (simulates the F3 non-nullable contract) | **17 tests fail**, including `PagedRead_WithUnconfiguredLooseMock_ReturnsCorrectDataAndTotalItems` and its `UserEntity` twin. The F3 guard is real, not a no-throw assertion. |
| `ReadOnlyPostgresRepository.IsAsyncCapable` → `=> true` (guard removed) | 3 Postgres tests fail. |
| `ReadOnlyMongoRepository`: `if (query is not IAsyncCursorSource<E>)` → `if (false)` | 3 Mongo tests fail. |
| **`ReadOnlyPostgresRepository`: both overrides renamed so the class silently inherits the DIM** — the exact failure mode the spec exists to prevent | 3 Postgres tests fail. Criterion is genuinely pinned. |
| `ReadOnlyService`: count moved after `ApplyPaging` | 6 tests fail, incl. `PagedRead_CountsBeforePaging`. |
| `UserEntityReadOnlyService`: `await this.GetAllAsync()` → `repository.GetAll()` (authorization skipped) | 5 tests fail, incl. `UserEntityPagedRead_AppliesAuthorizationFilterBeforeCounting`. |

**Independent reflection probe** (added to a sandbox copy, not shipped): built the realistic downstream shape `class X : MongoRepository<E>, ICustom where ICustom : IRepository<E>` and dumped `GetInterfaceMap(typeof(IReadOnlyRepository<E>))`. Both `TryCountAsync` and `TryMaterializeAsync` resolve to `ReadOnlyMongoRepository<E>` — the shipped async override, not the interface default body. Also re-surveyed `portfoliomatic`: `MockRepository<T>` / `MockReadOnlyRepository<T>` are hand-written implementers with no name collision on either new member, and its single `MockBehavior.Strict` double is of `IAccountHistoryReplayDomainService`, unrelated. No downstream source change required.

**Per-criterion verdict**: all 17 pass. The six focus items specifically: async path taken by both shipped providers (pinned by mutation, not just by a green assertion); F3 guard asserts `TotalItems == 5` and is backed by a direct mechanism pin (`UnconfiguredLooseMock_ReturnsTheNullSentinelRatherThanRunningTheDefaultBody`); semantic parity holds across the matrix with absolute-value assertions in `CrudServiceTests`/`UserEntityServiceTests` backing the relative parity matrix; graceful degradation needs no live DB (pure type test, confirmed by the degradation tests passing against a foreign queryable); authorization composes before the count (ordering pinned by a call log); encryption round-trips pass in both provider suites.

**Coverage gaps found (all advisory, none blocking)**:

1. **Multi-key sort has zero coverage** anywhere in the repo. `requirements.md` names it in the parity matrix, but every test uses a single-element sort array; `ThenBy` appears only in `ExpressionHelper.cs` and in no test file. The reflective `OrderBy`→`ThenBy` chain is the part of the pipeline most likely to behave differently on a real provider than on LINQ-to-objects.
2. **Filter coverage is one operation deep.** `ExpressionHelper` supports `contains`, `in`, `eq` and `ne`; every test uses `contains` on a string. Numeric values are untestable today (the pre-existing `FilterValueConverter` defect, correctly left alone), so `eq`/`ne`/`in` parity is unverified.
3. **The parity matrix is a cross-path consistency check, not a pre/post-change check.** Proven: the count-after-paging mutation broke both paths identically and `PagedRead_AsyncPathMatchesSynchronousPath` still passed. Absolute-value assertions elsewhere cover the correctness half, so this is a labelling issue rather than a hole.
4. **`TryCountAsync_OverProviderPipeline_MatchesTheSynchronousCount` does not prove what its message claims.** Its `Is.Not.Null` assertion (`"the async path must be taken, not the null-sentinel fallback"`) still passes when the provider inherits the synchronous DIM — I verified this with the DIM mutation. The override is actually pinned by the three sentinel/degradation tests. Worth re-wording so a future reader does not lean on it.
5. **No assertion that decryption runs on the async path.** `PostProcessCallCount` is asserted only in the hand-written/DIM (synchronous) test; the `StubAsyncRepository` tests never check it. The call site is unconditional so this is structurally safe, but one line would pin it.
6. **The new `CancellationToken` surface is entirely untested.** Neither the interface members nor the two new `protected` `BaseReadOnlyService` helpers are exercised with a non-default token, and the services pass nothing, so cancellation propagation is unverified end to end.
7. **No test drives `ReadOnlyService<E>.GetAllAsync` end to end through a real provider repository.** The provider suites call `TryCountAsync`/`TryMaterializeAsync` directly; the service-level path is covered only with fakes. The composition is simple enough that this is acceptable, but it is the one integration seam nothing crosses.

**Blockers**: None
**Next**: Safe to advance. Route to `df.solution-architect` for architecture validation (including the L6 `Microsoft.EntityFrameworkCore.Query.Internal` namespace correction at `architecture.md:130,166`), then `df.git-expert` for finalization — carrying forward that PR #136 is still open, so the implementation PR should wait for it or stack on `plan/async-paged-query-materialization`. Gaps 1 and 2 are worth a follow-up ticket alongside the agreed `FilterValueConverter` one; gaps 4-6 are one-line test edits that could be folded in before commit.
**Artifacts**: `C:\Code\tstuff-infrastructure\.specs\async-paged-query-materialization\work-log.md` (QA entry only — no source changed during QA)

## 2026-08-18 — Solution Architect — Architecture Validation

**Outcome**: Complete
**Summary**: Validated the uncommitted working tree on `feature/async-paged-query-materialization` (14 modified + 3 new files) against `architecture.md` and filled in the Architecture Validation section that Stage 3 left `_pending_`. **Result: Pass — no material drift, no rework required, nothing blocks shipping.**

Read the production diff directly rather than validating against the work log. Decision 1 is implemented as designed: both members on `IReadOnlyRepository<E>` carry the nullable sentinel returns (`Task<int?>` / `Task<List<E>?>`), a defaulted `CancellationToken`, and a synchronous default body. Decision 2 is implemented as designed: both providers guard with a pure pre-I/O type test and never by catching — `query is IAsyncEnumerable<E> && query.Provider is IAsyncQueryProvider` for Postgres, `query is IAsyncCursorSource<E>` for Mongo. Decision 3 is implemented as designed: `BaseReadOnlyService<E>` owns the async-or-sync choice once, including the null-`Task` guard, and both services route through it. Layering holds — Abstractions still references only `TStuff.Domain`, Application still references no provider package. Invariants intact in the diff: authorization composes before the count, count precedes paging, `PostProcessQueryResults` after materialization, count stays `int`, and the only surviving `Task.FromResult` is the out-of-scope non-paged overload.

**Ruling on the three deviations.**

**D1 — the EF namespace: my error, accepted, and corrected in `architecture.md`.** `Microsoft.EntityFrameworkCore.Query.Internal.IAsyncQueryProvider` is the EF Core 2.x location and does not exist in 9.0.2. I re-verified independently by reflection over the pinned assembly rather than accepting three stages' agreement: `Query.Internal.IAsyncQueryProvider` resolves to nothing; `Query.IAsyncQueryProvider` is present, `IsPublic` and `IsVisible`. Worth recording *why* the error happened, because it says something about the F2 finding's reliability: my Stage 3 probe compiled against the **correct** namespace and produced the 0-warnings/no-EF1001 result, so the finding itself always held — I then transcribed the wrong namespace into the document from EF 2.x-era memory. The conclusion was sound; only the prose was wrong. Corrected all three occurrences (F2 finding, Decision 2 code sketch, EF1001 fallback note) plus the `using` line in the sketch, with an inline note so the correction is auditable. The engineer was right to fix the code and right to leave the spec to me.

**D2 — `CancellationToken` on the two `BaseReadOnlyService<E>` helpers: agreed, adopted into the design.** Consistent with intent. The reviewer applied my own rule more consistently than my sketch did — the Assumptions section justifies the defaulted token on the interface because adding a parameter to a published surface later is binary-breaking with no major-version signal, and new `protected` members on a published subclassable base class are the same kind of surface. Omitting it from Decision 3 was an internal inconsistency in my document, not a boundary. Updated the Decision 3 sketch to match what shipped.

**D3 — `WriteRepository_InheritsTheAsyncOverrides` (Postgres + Mongo): belongs, in scope.** It closes a gap in *my* verification strategy. The design rests on providers overriding rather than inheriting the default, and interface re-declaration re-maps members, so the resolution is a real mechanism that could silently regress. The test separates the outcomes precisely — the override returns the `null` sentinel on a foreign queryable where the default body would return non-null. The Mongo counterpart is correct: identical risk, and it matches the real downstream shape. QA's mutation of renaming the Postgres overrides killing 3 tests confirms this is genuinely pinned, not merely asserted.

**Verdict on QA's seven advisory gaps: none is architectural drift, none blocks shipping.** Gaps 1 and 2 (multi-key sort, filter operations beyond `contains`) are real gaps against my own parity matrix, and partly my under-specification — I named multi-key sort without noting that `ApplySorting` and `ApplyFiltering` are untouched by this change, so the same expression tree reaches the provider before and after and the pre/post risk is nil. Agreeing with QA: follow-up ticket alongside the `FilterValueConverter` one, which is what blocks numeric-filter testing. Gap 3 is a labelling issue — cross-path parity is the right test for the failure mode this change actually introduces, and the pre/post criterion is carried by the absolute-value assertions and `PagedRead_CountsBeforePaging`. Gaps 5, 6 and 7 I accept as-is: decryption is on the single shared path both branches converge into and cannot run on one and not the other; the `CancellationToken` surface is deliberately inert with no caller able to supply one today, and I confirmed by reading that both helpers thread it through rather than dropping it; and the missing service-through-real-provider E2E is not a deviation at all, since my Verification Strategy deliberately split provider-suite and fake-based coverage because the provider suites are environment-gated.

**The one item I would fold in if anything is folded in: gap 4.** Not for coverage — the override is genuinely pinned by D3's tests and by QA's mutation — but because an assertion message that claims coverage it does not provide is a false-confidence defect. That is the same class of error as my `.Internal` mistake, which rode unchallenged through three stages precisely because it read as authoritative. Re-wording it and the gap-3 test name is a two-line change. Entirely optional; I am not gating on it.

Confirmed the environment-gating condition in my Verification Strategy was met: the provider suites genuinely ran (Postgres live on `localhost:5432`, Docker running), 186 passed / 0 failed / **0 skipped**. The `TStuff.Application.Tests` result alone would not have been sufficient to call this verified, and it was not relied on alone. Warning histogram byte-identical to the `a4ce17e` baseline with 0 `EF1001`, so the guard's silence is meaningful — the reviewer having separately proved the analyzer is live in this build.

**Blockers**: None
**Next**: `df.git-expert` for finalization. Carry forward that PR #136 (planning artifacts) is still open, so the implementation PR should either wait for #136 to merge or be stacked on `plan/async-paged-query-materialization` as base. Optionally route the gap-4 wording fix to `df.software-engineer-csharp` first; it does not gate. Follow-up ticket recommended for multi-key-sort and multi-operation-filter parity coverage plus the `FilterValueConverter` defect.
**Artifacts**: `C:\Code\tstuff-infrastructure\.specs\async-paged-query-materialization\architecture.md` (Architecture Validation section completed; three `Query.Internal` namespace occurrences corrected; Decision 3 sketch updated to include the adopted `CancellationToken`). No source code changed during validation.

## 2026-08-18 — Software Engineer C# — Rework (QA gap 4)

**Outcome**: Complete
**Summary**: Corrected the misleading assertion message QA found by mutation testing, in both provider suites. No production code, no test logic, and no coverage changed — only the failure messages.

QA is right and the message was wrong. `Assert.That(actual, Is.Not.Null, ...)` over a provider-backed pipeline claimed it proved "the async path must be taken, not the null-sentinel fallback", but the synchronous default interface body also returns non-null, so the assertion passes either way. It established only that the pipeline did not degrade — never that the override ran.

Replaced with a message that states what the assertion actually establishes and points at the tests that do pin the override:

> `"a provider-backed pipeline must not degrade to the null sentinel; this does not by itself prove the override ran, which the degradation tests pin"`

**Fixed four occurrences, not the one QA cited.** The same message was on the `TryMaterializeAsync_OverProviderPipeline_MatchesTheSynchronousResult` assertion in both suites and carried the identical flaw for the identical reason. Fixing only the count variant would have left the same false claim standing in three other places.

I also re-read the surrounding comments in both files for the same class of overclaim and found none. Two nearby claims are accurate and were left alone: `ComposedPipeline_StaysBackedBy*` asserts the guard's own type predicates directly, and the degradation tests' "a null here also proves the repository overrides the default rather than inheriting it" is sound, because the inherited default would return `0` and an empty list rather than `null` — that asymmetry is exactly what makes the sentinel a valid override probe.

Taking the architect's framing seriously: the defect here was not the test, it was a comment that read as authoritative while overstating its evidence — the same failure mode as the `.Internal` namespace error riding through three stages. Worth noting that the assertion message I wrote was the one place in this change where I asserted coverage I had not verified.

**Not changed, as directed**: gaps 3, 5, 6 and 7 (all explicitly accepted by the architect), and gaps 1 and 2 (multi-key sort and filter-operation depth — real but not pre/post risks, since `ApplySorting`/`ApplyFiltering` are untouched and the same expression tree reaches the provider before and after; follow-up ticket alongside the `FilterValueConverter` one, not in scope here).

**Blockers**: None
**Next**: `df.doc-maintainer`, then `df.git-expert` for finalization. Still carrying forward that PR #136 (planning artifacts) is open, so the implementation PR should either wait for it to merge or stack on `plan/async-paged-query-materialization` as base.

**Build**: `dotnet build TStuff.sln -c Release --no-incremental` from `Net/` — **0 errors, 42 warnings**, warning-code distribution still byte-identical to the pre-change clean-worktree baseline. **0 EF1001**, no new nullable warnings.

**Tests**: `dotnet test TStuff.sln -c Release` — **186 passed, 0 failed**, unchanged from the previous stage as expected for a message-only edit. Postgres was live on `localhost:5432` and Docker was available, so **no suite is reported as not-run**.

- `TStuff.Application.Tests` — 84 / 0
- `TStuff.Infrastructure.Data.Postgres.Tests` — 43 / 0
- `TStuff.Infrastructure.Data.Mongo.Tests` — 33 / 0
- `TStuff.Presentation.Tests` — 10 / 0
- `TStuff.Notifications.Smtp.Tests` — 16 / 0

**Artifacts**: `Net/TStuff.Infrastructure.Data.Postgres.Tests/ReadOnlyPostgresRepositoryTests.cs`, `Net/TStuff.Infrastructure.Data.Mongo.Tests/ReadOnlyMongoRepositoryTests.cs`

## 2026-08-18 — df.doc-maintainer — Documentation

**Outcome**: Complete
**Summary**: Swept the living documentation against the shipped working tree. The T9/rework docs are accurate and complete — I verified each claim against the source rather than against the work log, and changed nothing in them.

Checked against `IReadOnlyRepository.cs`, `BaseReadOnlyService.cs` and both provider repositories: the signatures quoted in `.docs/data-access.md`, `.docs/querying.md` and `Net/TStuff.Infrastructure.Data.Postgres/README.md` match the shipped ones including the defaulted `CancellationToken`; the guard table's predicates match the code (`query is IAsyncEnumerable<E> && query.Provider is IAsyncQueryProvider`, `query is IAsyncCursorSource<E>`); the README's claim that `PostgresRepository<E>` also overrides is true by inheritance (`PostgresRepository<E> : ReadOnlyPostgresRepository<E>`), as is the Mongo equivalent; the README snippet's two `using` directives are the correct ones. `querying.md`'s pipeline steps 4 and 6 now read as awaited with the separate-count caveat retained.

**One change made.** `.docs/testing.md` — the "Conventions for new tests" bullet directs test authors to mock at the repository boundary, and that instruction was silently incomplete after this change. Added one bullet: a loose mock needs no setup for the new members (the sentinel path handles it), while a `MockBehavior.Strict` or `DefaultValue.Mock` double does, with a link to the existing detail in `data-access.md#async-materialization`. This is the nearest doc to whoever writes the next service test, and the `DefaultValue.Mock` failure mode is silent (empty `Data`, correct `TotalItems`), so it is worth the one line. The detail itself was not duplicated.

**`AGENTS.md` needs no change — verified, not assumed.** Its docs index lists topics, not members, and no doc file was added or moved. No file paths moved, so no route is stale. No new module, package or entry point was introduced (the two new test helper files are internal to `TStuff.Application.Tests`, which `AGENTS.md` already names). The "Prefer additive changes and virtual override points" rule is what this change followed, not something it invalidated. Nothing in the "Known drift" list is affected, and nothing new belongs there: the change is complete, not partial.

**Deliberately not documented.** The three pre-existing defects (`FilterValueConverter` dropping numeric filter values, unguarded `ToLower()` in `ApplySearchTerm`, `Queryable.OrderBy` requiring `IOrderedQueryable<T>`) — no living doc makes a claim they contradict, and documenting them here would misattribute them to this change; the first has a follow-up ticket planned. `.docs/conventions.md:21` ("Public members on base classes are `virtual`") is contradicted by the new non-`virtual` provider members, but equally by every pre-existing member on those same classes (`GetAll`, `GetById`, `GetByIds`, `PostProcessQueryResults`) — pre-existing drift, out of scope. No Mongo package README was created: the Mongo provider has never had one, `data-access.md`'s guard table covers it, and a new file for one table row is not proportionate. `.docs/architecture.md` needed nothing — it describes layers and the `Controller → Service → Repository` pipeline, neither of which changed, and the layer boundary that forced this design is intact.

**Blockers**: None
**Next**: `df.git-expert` for finalization. Still carrying forward that PR #136 (planning artifacts) is open, so the implementation PR should either wait for it to merge or stack on `plan/async-paged-query-materialization` as base.
**Artifacts**: `C:\Code\tstuff-infrastructure\.docs\testing.md`

## 2026-08-18 — df.git-expert — Git Finalization

**Outcome**: Complete
**Summary**: Confirmed every gate before touching the index: eleven work-log entries, all `Complete` except the superseded first Plan entry; review approved with the one Medium and four Lows fixed in a rework pass; QA passing all 17 criteria with mutation testing rather than green assertions alone; architecture validation Pass with no required rework; documentation swept. Branch context still matched the spec, and the only untracked files were the two intended test helpers plus the new test file — no build output, nothing ignored, nothing stray.

**Split into two commits**, following the one-purpose-per-commit convention the merged history shows (`#125`-`#131` each land as a single Conventional Commit) and the precedent already set on this branch, where planning artifacts committed separately from content:

- `5abd1e1` — `feat: materialize paged reads asynchronously through provider async LINQ`. The shipping change: the two new default interface members, both provider overrides, the `BaseReadOnlyService<E>` helpers, the service call sites, the tests, and the three `.docs/` files plus the Postgres README. `.docs/` belongs with the code because `AGENTS.md` requires the living docs to move with the behavior they describe.
- This commit — spec-folder bookkeeping only: the architect's `.Internal` namespace corrections and filled-in validation section in `architecture.md`, and every stage's `work-log.md` entries. Process metadata, not library content; keeping it out of the `feat:` commit leaves that commit a clean record of what actually ships to consumers.

**PR opened as a draft, stacked on `plan/async-paged-query-materialization`.** Base is the plan branch rather than `main`, exactly as recorded at startup — `0b9c15f` is an ancestor of this branch, so targeting `main` would drag the four planning artifacts into the diff. GitHub will retarget this PR to `main` automatically when #136 merges. I did not merge #136; it is a human's call and it is in front of a reviewer.

Draft for three reasons, and I would have chosen it independently of the standing rule. It is stacked on an unmerged PR, so merging it before #136 would land in the wrong order. `tstuff-net-ci.yml` publishes `1.1.${run_number}` to GitHub Packages on every push to `main`, so a merge here ships a package version to downstream consumers — that deserves a human gate, not an automatic one. And `AGENTS.md` is explicit that these are published packages whose public surface breaks consumers; this change is additive by design, but the person who decided Q-001 should be the one who confirms the shipped shape matches what they approved.

**Follow-ups recorded, not fixed** — in the PR body under "Follow-ups", where the reviewer will see them while the context is live. I deliberately did not open GitHub issues: the tracker has never been used in this repository (zero issues, all work has flowed through PRs), and inventing a tracking convention during a finalization step is not my call. Three items, all pre-existing or inherited, none introduced here: the `FilterValueConverter` defect that silently drops numeric filter values; multi-key sort having zero coverage repo-wide, with `ThenBy` appearing in `ExpressionHelper.cs` and no test file; and filter parity being verified only for `contains` on strings, since the converter defect makes numeric `eq`/`ne`/`in` untestable today. The doc-maintainer's decision to keep these out of the living docs stands and I did not revisit it.
**Blockers**: None
**Next**: Human review. Merge PR #136 first, then this one — or retarget this PR to `main` manually if #136 is closed instead of merged. Nothing further is queued for this spec; `stage: done`, `status: complete`.
**Artifacts**: `C:\Code\tstuff-infrastructure\.specs\async-paged-query-materialization\work-log.md`, `C:\Code\tstuff-infrastructure\.specs\async-paged-query-materialization\architecture.md`
