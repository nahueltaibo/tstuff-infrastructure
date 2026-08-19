using MongoDB.Driver;
using MongoDB.Driver.Linq;
using TStuff.Application.Abstractions.Services;
using TStuff.Application.Abstractions.Data.Repositories;
using TStuff.Domain.Entities;

namespace TStuff.Infrastructure.Data.Mongo.Repositories
{
    public class ReadOnlyMongoRepository<E> : BaseMongoRepository<E>, IReadOnlyRepository<E> where E : Entity
    {
        public ReadOnlyMongoRepository(IMongoDatabase database, IEncryptionService? encryptionService = null) 
            : base(database, encryptionService)
        {
        }

        public IQueryable<E> GetAll()
        {
            // Return the queryable without materializing - this allows MongoDB to handle filtering/sorting/pagination
            // Note: Encryption will be processed after query execution in the service layer
            return collection.AsQueryable();
        }

        /// <summary>
        /// Counts <paramref name="query"/> with the MongoDB driver's asynchronous LINQ path.
        /// Returns <c>null</c> when the queryable is not backed by the driver, so the caller falls back
        /// to the synchronous path.
        /// </summary>
        public async Task<int?> TryCountAsync(IQueryable<E> query, CancellationToken cancellationToken = default)
        {
            if (query is not IAsyncCursorSource<E>)
            {
                return null;
            }

            return await query.CountAsync(cancellationToken);
        }

        /// <summary>
        /// Materializes <paramref name="query"/> with the MongoDB driver's asynchronous LINQ path.
        /// Returns <c>null</c> when the queryable is not backed by the driver, so the caller falls back
        /// to the synchronous path.
        /// </summary>
        public async Task<List<E>?> TryMaterializeAsync(IQueryable<E> query, CancellationToken cancellationToken = default)
        {
            // A pure type test, evaluated before any connection is used. The driver's async extensions
            // throw ArgumentException on a foreign queryable, so degradation must be detected by type
            // rather than by catching — catching would also swallow genuine translation failures.
            if (query is not IAsyncCursorSource<E>)
            {
                return null;
            }

            return await query.ToListAsync(cancellationToken);
        }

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
            var result = collection.FindSync(e => e.Id == id).SingleOrDefault();
            if (result != null) ProcessEncryption(result, false);
            return result;
        }

        public async Task<E?> GetByIdAsync(string id)
        {
            var cursor = await collection.FindAsync(e => e.Id == id);
            var result = await cursor.SingleOrDefaultAsync();
            if (result != null) ProcessEncryption(result, false);
            return result;
        }

        public IEnumerable<E> GetByIds(IEnumerable<string> ids)
        {
            var filter = Builders<E>.Filter.In(e => e.Id, ids);
            var cursor = collection.Find(filter);
            var results = cursor.ToList();
            results.ForEach(e => ProcessEncryption(e, false));
            return results;
        }

        public async Task<IEnumerable<E>> GetByIdsAsync(IEnumerable<string> ids)
        {
            var filter = Builders<E>.Filter.In(e => e.Id, ids);
            var cursor = await collection.FindAsync(filter);
            var results = await cursor.ToListAsync();
            results.ForEach(e => ProcessEncryption(e, false));
            return results;
        }
    }
}
