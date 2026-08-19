using TStuff.Domain.Entities;

namespace TStuff.Application.Abstractions.Data.Repositories
{
    public interface IReadOnlyRepository<E> where E : Entity
    {
        IQueryable<E> GetAll();

        E? GetById(string id);

        Task<E?> GetByIdAsync(string id);

        Task<IEnumerable<E>> GetByIdsAsync(IEnumerable<string> ids);

        IEnumerable<E> GetByIds(IEnumerable<string> ids);

        /// <summary>
        /// Post-process query results after materialization (e.g., decryption)
        /// </summary>
        /// <param name="entities">Collection of entities to process</param>
        void PostProcessQueryResults(IEnumerable<E> entities);

        /// <summary>
        /// Counts <paramref name="query"/> asynchronously.
        /// </summary>
        /// <remarks>
        /// Returns <c>null</c> when this repository cannot execute the query asynchronously — the caller
        /// must then fall back to the synchronous path (<c>query.Count()</c>). The shipped Postgres and
        /// Mongo repositories override this member and return <c>null</c> only when the queryable is not
        /// backed by their provider's async infrastructure (for example a re-composed in-memory queryable
        /// handed back by a custom authorizer). Detect that with a type test performed <i>before</i> the
        /// provider's async extension is called — never by catching an exception.
        /// <para>
        /// The default implementation is correct but synchronous. A custom repository that does not
        /// override it keeps blocking a thread pool thread per round trip.
        /// </para>
        /// </remarks>
        /// <param name="query">The composed queryable to count.</param>
        /// <param name="cancellationToken">Token used to cancel the operation.</param>
        /// <returns>The count, or <c>null</c> if the query was not counted asynchronously.</returns>
        Task<int?> TryCountAsync(IQueryable<E> query, CancellationToken cancellationToken = default)
            => Task.FromResult<int?>(query.Count());

        /// <summary>
        /// Materializes <paramref name="query"/> asynchronously.
        /// </summary>
        /// <remarks>
        /// Returns <c>null</c> when this repository cannot execute the query asynchronously — the caller
        /// must then fall back to the synchronous path (<c>query.ToList()</c>). See
        /// <see cref="TryCountAsync"/> for the detection and override guidance, which applies identically.
        /// </remarks>
        /// <param name="query">The composed queryable to materialize.</param>
        /// <param name="cancellationToken">Token used to cancel the operation.</param>
        /// <returns>The materialized results, or <c>null</c> if the query was not materialized asynchronously.</returns>
        Task<List<E>?> TryMaterializeAsync(IQueryable<E> query, CancellationToken cancellationToken = default)
            => Task.FromResult<List<E>?>(query.ToList());
    }
}
