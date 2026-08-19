using TStuff.Application.Abstractions.Data.Repositories;
using TStuff.Domain.Entities;

namespace TStuff.Application.Tests.Helpers
{
    /// <summary>
    /// A hand-written implementer that does <b>not</b> override <c>TryCountAsync</c> /
    /// <c>TryMaterializeAsync</c>, mirroring the downstream <c>MockReadOnlyRepository&lt;T&gt;</c> in
    /// portfoliomatic. Paged reads through it must run the default interface implementations and still
    /// return correct results, which is the compatibility posture Q-001 chose.
    /// </summary>
    internal class FakeReadOnlyRepository<E> : IReadOnlyRepository<E> where E : Entity
    {
        protected readonly List<E> items;

        internal FakeReadOnlyRepository(IEnumerable<E> items)
        {
            this.items = items.ToList();
        }

        internal int PostProcessCallCount { get; private set; }

        public virtual IQueryable<E> GetAll() => items.AsQueryable();

        public E? GetById(string id) => items.FirstOrDefault(e => e.Id == id);

        public Task<E?> GetByIdAsync(string id) => Task.FromResult<E?>(GetById(id));

        public IEnumerable<E> GetByIds(IEnumerable<string> ids)
            => items.Where(e => e.Id != null && ids.Contains(e.Id)).ToList();

        public Task<IEnumerable<E>> GetByIdsAsync(IEnumerable<string> ids)
            => Task.FromResult<IEnumerable<E>>(GetByIds(ids));

        public void PostProcessQueryResults(IEnumerable<E> entities) => PostProcessCallCount++;
    }

    /// <summary>
    /// Returns values from the async members that the queryable could not possibly have produced, so a
    /// test can tell whether the service consumed them or silently fell back to the synchronous path.
    /// Hands out a <see cref="TrackingQueryable{E}"/> so the same test can assert the queryable was
    /// never executed.
    /// </summary>
    internal sealed class StubAsyncRepository<E> : FakeReadOnlyRepository<E>, IReadOnlyRepository<E> where E : Entity
    {
        private readonly int stubCount;
        private readonly List<E> stubPage;
        private TrackingQueryable<E>? root;

        internal StubAsyncRepository(IEnumerable<E> items, int stubCount, IEnumerable<E> stubPage)
            : base(items)
        {
            this.stubCount = stubCount;
            this.stubPage = stubPage.ToList();
        }

        internal int TryCountCallCount { get; private set; }

        internal int TryMaterializeCallCount { get; private set; }

        internal TrackingQueryProvider<E>? Tracker => root?.Tracker;

        public override IQueryable<E> GetAll()
        {
            root = new TrackingQueryable<E>(items);
            return root;
        }

        public async Task<int?> TryCountAsync(IQueryable<E> query, CancellationToken cancellationToken = default)
        {
            TryCountCallCount++;
            await Task.Yield();
            return stubCount;
        }

        public async Task<List<E>?> TryMaterializeAsync(IQueryable<E> query, CancellationToken cancellationToken = default)
        {
            TryMaterializeCallCount++;
            await Task.Yield();
            return stubPage;
        }
    }

    /// <summary>
    /// Always returns the <c>null</c> sentinel, i.e. "not materialized asynchronously". The service must
    /// fall back to the synchronous path and still produce correct results.
    /// </summary>
    internal sealed class NullSentinelRepository<E> : FakeReadOnlyRepository<E>, IReadOnlyRepository<E> where E : Entity
    {
        internal NullSentinelRepository(IEnumerable<E> items) : base(items)
        {
        }

        internal int TryCountCallCount { get; private set; }

        internal int TryMaterializeCallCount { get; private set; }

        public Task<int?> TryCountAsync(IQueryable<E> query, CancellationToken cancellationToken = default)
        {
            TryCountCallCount++;
            return Task.FromResult<int?>(null);
        }

        public Task<List<E>?> TryMaterializeAsync(IQueryable<E> query, CancellationToken cancellationToken = default)
        {
            TryMaterializeCallCount++;
            return Task.FromResult<List<E>?>(null);
        }
    }

    /// <summary>
    /// Returns a <c>null</c> <see cref="Task"/> rather than a completed one — what some mocking
    /// frameworks hand back for an unconfigured member. Exercises the service-side null-Task guard.
    /// </summary>
    internal sealed class NullTaskRepository<E> : FakeReadOnlyRepository<E>, IReadOnlyRepository<E> where E : Entity
    {
        internal NullTaskRepository(IEnumerable<E> items) : base(items)
        {
        }

        public Task<int?> TryCountAsync(IQueryable<E> query, CancellationToken cancellationToken = default) => null!;

        public Task<List<E>?> TryMaterializeAsync(IQueryable<E> query, CancellationToken cancellationToken = default) => null!;
    }

    /// <summary>
    /// Mirrors a shipped provider: a pure type test decides whether the queryable can be executed
    /// asynchronously, and anything re-composed elsewhere (for example by a custom authorizer) degrades
    /// to the <c>null</c> sentinel instead of throwing.
    /// </summary>
    internal sealed class GuardedFakeRepository<E> : FakeReadOnlyRepository<E>, IReadOnlyRepository<E> where E : Entity
    {
        private readonly IList<string>? callLog;

        internal GuardedFakeRepository(IEnumerable<E> items, IList<string>? callLog = null) : base(items)
        {
            this.callLog = callLog;
        }

        internal int AsyncCallCount { get; private set; }

        internal int DegradedCallCount { get; private set; }

        public override IQueryable<E> GetAll() => new TrackingQueryable<E>(items);

        private static bool IsAsyncCapable(IQueryable<E> query) => query.Provider is TrackingQueryProvider<E>;

        public async Task<int?> TryCountAsync(IQueryable<E> query, CancellationToken cancellationToken = default)
        {
            callLog?.Add("count");

            if (!IsAsyncCapable(query))
            {
                DegradedCallCount++;
                return null;
            }

            AsyncCallCount++;
            await Task.Yield();
            return query.Count();
        }

        public async Task<List<E>?> TryMaterializeAsync(IQueryable<E> query, CancellationToken cancellationToken = default)
        {
            callLog?.Add("materialize");

            if (!IsAsyncCapable(query))
            {
                DegradedCallCount++;
                return null;
            }

            AsyncCallCount++;
            await Task.Yield();
            return query.ToList();
        }
    }

    /// <summary>
    /// Completes its async members only when the test says so, which is how the paged read proves it
    /// genuinely awaits them rather than wrapping already-completed work in <c>Task.FromResult</c>.
    /// </summary>
    internal sealed class DeferredRepository<E> : FakeReadOnlyRepository<E>, IReadOnlyRepository<E> where E : Entity
    {
        private readonly TaskCompletionSource<int?> countGate =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        private readonly TaskCompletionSource<List<E>?> materializeGate =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        internal DeferredRepository(IEnumerable<E> items) : base(items)
        {
        }

        internal void CompleteCount(int value) => countGate.SetResult(value);

        internal void CompleteMaterialize(IEnumerable<E> value) => materializeGate.SetResult(value.ToList());

        public Task<int?> TryCountAsync(IQueryable<E> query, CancellationToken cancellationToken = default)
            => countGate.Task;

        public Task<List<E>?> TryMaterializeAsync(IQueryable<E> query, CancellationToken cancellationToken = default)
            => materializeGate.Task;
    }
}
