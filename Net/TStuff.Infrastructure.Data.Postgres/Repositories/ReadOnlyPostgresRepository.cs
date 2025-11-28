using Microsoft.EntityFrameworkCore;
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
