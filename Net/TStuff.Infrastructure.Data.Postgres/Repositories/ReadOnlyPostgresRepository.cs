using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;
using TStuff.Application.Abstractions.Data.Repositories;
using TStuff.Application.Abstractions.Services;
using TStuff.Domain.Entities;
using TStuff.Infrastructure.Data.Postgres.Configuration;

namespace TStuff.Infrastructure.Data.Postgres.Repositories
{
    public class ReadOnlyPostgresRepository<E> : BasePostgresRepository<E>, IReadOnlyRepository<E> 
        where E : Entity
    {
        public ReadOnlyPostgresRepository(
            TStuffDbContext context, 
            IEncryptionService? encryptionService = null) 
            : base(context, encryptionService, useTracking: false)
        {
        }

        public IQueryable<E> GetAll()
        {
            // Return AsNoTracking queryable for read-only operations
            // Encryption will be processed after query execution in the service layer
            return GetQueryable();
        }

        /// <summary>
        /// Counts <paramref name="query"/> with EF Core's asynchronous provider path.
        /// Returns <c>null</c> when the queryable is not backed by EF Core, so the caller falls back
        /// to the synchronous path.
        /// </summary>
        public async Task<int?> TryCountAsync(IQueryable<E> query, CancellationToken cancellationToken = default)
        {
            if (!IsAsyncCapable(query))
            {
                return null;
            }

            return await query.CountAsync(cancellationToken);
        }

        /// <summary>
        /// Materializes <paramref name="query"/> with EF Core's asynchronous provider path.
        /// Returns <c>null</c> when the queryable is not backed by EF Core, so the caller falls back
        /// to the synchronous path.
        /// </summary>
        public async Task<List<E>?> TryMaterializeAsync(IQueryable<E> query, CancellationToken cancellationToken = default)
        {
            if (!IsAsyncCapable(query))
            {
                return null;
            }

            return await query.ToListAsync(cancellationToken);
        }

        /// <summary>
        /// Both EF Core guards are checked together because its two extensions require different things:
        /// <c>ToListAsync</c> needs an <see cref="IAsyncEnumerable{T}"/> source and <c>CountAsync</c> needs
        /// an <c>IAsyncQueryProvider</c>. This is a pure type test, evaluated before any connection is used,
        /// so a queryable that has been re-composed in memory degrades without an exception being thrown.
        /// </summary>
        /// <remarks>
        /// If <c>IAsyncQueryProvider</c> ever starts producing EF1001 on an EF Core upgrade, drop that half
        /// of the conjunction and keep the <see cref="IAsyncEnumerable{T}"/> check — it is the load-bearing one.
        /// </remarks>
        private static bool IsAsyncCapable(IQueryable<E> query)
            => query is IAsyncEnumerable<E> && query.Provider is IAsyncQueryProvider;

        /// <summary>
        /// Process encryption/decryption on a collection of entities.
        /// This should be called after query materialization to handle encrypted properties.
        /// </summary>
        /// <param name="entities">The collection of entities to process</param>
        /// <param name="encrypt">True to encrypt, false to decrypt</param>
        public void ProcessEncryptionOnCollection(IEnumerable<E> entities, bool encrypt = false)
        {
            foreach (var entity in entities)
            {
                ProcessEncryption(entity, encrypt);
            }
        }

        /// <summary>
        /// Post-process query results after materialization - decrypts encrypted fields
        /// </summary>
        public void PostProcessQueryResults(IEnumerable<E> entities)
        {
            ProcessEncryptionOnCollection(entities, encrypt: false);
        }

        public E? GetById(string id)
        {
            var result = dbSet.AsNoTracking().FirstOrDefault(e => e.Id == id);
            if (result != null) ProcessEncryption(result, false);
            return result;
        }

        public async Task<E?> GetByIdAsync(string id)
        {
            var result = await dbSet.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
            if (result != null) ProcessEncryption(result, false);
            return result;
        }

        public IEnumerable<E> GetByIds(IEnumerable<string> ids)
        {
            var idList = ids?.ToList() ?? new List<string>();
            if (idList.Count == 0)
            {
                return Enumerable.Empty<E>();
            }

            var results = dbSet.AsNoTracking()
                .Where(e => idList.Contains(e.Id))
                .ToList();
            
            foreach (var result in results)
            {
                ProcessEncryption(result, false);
            }
            
            return results;
        }

        public async Task<IEnumerable<E>> GetByIdsAsync(IEnumerable<string> ids)
        {
            var idList = ids?.ToList() ?? new List<string>();
            if (idList.Count == 0)
            {
                return Enumerable.Empty<E>();
            }

            var results = await dbSet.AsNoTracking()
                .Where(e => idList.Contains(e.Id))
                .ToListAsync();
            
            foreach (var result in results)
            {
                ProcessEncryption(result, false);
            }
            
            return results;
        }
    }
}
