using System.Collections;
using System.Linq.Expressions;

namespace TStuff.Application.Tests.Helpers
{
    /// <summary>
    /// An <see cref="IQueryable{T}"/> that keeps one provider instance alive across composition.
    /// </summary>
    /// <remarks>
    /// Two properties make it useful here. A fake repository can recognise "its own" queryable with a
    /// pure type test on <see cref="Provider"/>, the way <c>ReadOnlyPostgresRepository</c> tests for
    /// <c>IAsyncQueryProvider</c> and <c>ReadOnlyMongoRepository</c> tests for <c>IAsyncCursorSource</c>;
    /// and the provider records every execution, so a test can assert that a paged read which went down
    /// the async path never counted or materialized the queryable synchronously.
    /// <para>
    /// A plain <c>List.AsQueryable()</c> cannot serve either purpose: <c>EnumerableQuery</c> creates a new
    /// provider instance for every composed step, so provider identity does not survive the pipeline.
    /// </para>
    /// </remarks>
    /// <remarks>
    /// Implements <see cref="IOrderedQueryable{T}"/> as well as <see cref="IQueryable{T}"/> because
    /// <c>Queryable.OrderBy</c> casts whatever the provider returns to <see cref="IOrderedQueryable{T}"/>,
    /// and the sorting stage of the pipeline invokes it reflectively. Neither interface adds members.
    /// </remarks>
    internal sealed class TrackingQueryable<E> : IOrderedQueryable<E>
    {
        private readonly IQueryable<E> inner;
        private readonly TrackingQueryProvider<E> provider;

        internal TrackingQueryable(IEnumerable<E> items)
        {
            inner = items.AsQueryable();
            provider = new TrackingQueryProvider<E>(inner.Provider);
        }

        internal TrackingQueryable(IQueryable<E> inner, TrackingQueryProvider<E> provider)
        {
            this.inner = inner;
            this.provider = provider;
        }

        /// <summary>The execution counters, shared by every queryable composed off this one.</summary>
        internal TrackingQueryProvider<E> Tracker => provider;

        public Type ElementType => inner.ElementType;

        public Expression Expression => inner.Expression;

        public IQueryProvider Provider => provider;

        public IEnumerator<E> GetEnumerator()
        {
            provider.NotifyEnumerated();
            return inner.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    /// <summary>
    /// Delegates to the underlying LINQ-to-objects provider but preserves its own identity across
    /// <c>Where</c> / <c>OrderBy</c> / <c>Skip</c> / <c>Take</c>, and counts executions.
    /// </summary>
    internal sealed class TrackingQueryProvider<E> : IQueryProvider
    {
        private readonly IQueryProvider inner;

        internal TrackingQueryProvider(IQueryProvider inner)
        {
            this.inner = inner;
        }

        /// <summary>Number of scalar executions, i.e. how many times <c>Count()</c> ran.</summary>
        internal int ExecuteCount { get; private set; }

        /// <summary>Number of enumerations, i.e. how many times <c>ToList()</c> ran.</summary>
        internal int EnumerateCount { get; private set; }

        internal void NotifyEnumerated() => EnumerateCount++;

        public IQueryable CreateQuery(Expression expression) => CreateQuery<E>(expression);

        public IQueryable<TElement> CreateQuery<TElement>(Expression expression)
        {
            var created = inner.CreateQuery<TElement>(expression);

            if (typeof(TElement) == typeof(E) && created is IQueryable<E> typed)
            {
                return (IQueryable<TElement>)(object)new TrackingQueryable<E>(typed, this);
            }

            return created;
        }

        public object? Execute(Expression expression)
        {
            ExecuteCount++;
            return inner.Execute(expression);
        }

        public TResult Execute<TResult>(Expression expression)
        {
            ExecuteCount++;
            return inner.Execute<TResult>(expression);
        }
    }
}
