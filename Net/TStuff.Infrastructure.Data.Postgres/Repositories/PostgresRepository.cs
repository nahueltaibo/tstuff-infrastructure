using Microsoft.EntityFrameworkCore;
using TStuff.Application.Abstractions.Data.Repositories;
using TStuff.Application.Abstractions.Services;
using TStuff.Domain.Entities;
using TStuff.Infrastructure.Data.Postgres.Configuration;

namespace TStuff.Infrastructure.Data.Postgres.Repositories
{
    public class PostgresRepository<E> : ReadOnlyPostgresRepository<E>, IRepository<E> 
        where E : Entity
    {
        public PostgresRepository(
            TStuffDbContext context, 
            IEncryptionService? encryptionService = null)
            : base(context, encryptionService)
        {
        }

        public void Add(E entity)
        {
            using (EncryptForWrite(entity))
            {
                dbSet.Add(entity);
                context.SaveChanges();
            }
        }

        public async Task AddAsync(E entity)
        {
            using (EncryptForWrite(entity))
            {
                await dbSet.AddAsync(entity);
                await context.SaveChangesAsync();
            }
        }

        public void AddRange(IEnumerable<E> entities)
        {
            var entityList = entities.ToList();

            using (EncryptForWriteRange(entityList))
            {
                // Note: This calls SaveChanges, which automatically sets timestamps
                dbSet.AddRange(entityList);
                context.SaveChanges();
            }
        }

        public async Task AddRangeAsync(IEnumerable<E> entities)
        {
            var entityList = entities.ToList();

            using (EncryptForWriteRange(entityList))
            {
                // Note: This calls SaveChangesAsync, which automatically sets timestamps
                await dbSet.AddRangeAsync(entityList);
                await context.SaveChangesAsync();
            }
        }

        public void Delete(E entity)
        {
            dbSet.Remove(entity);
            context.SaveChanges();
        }

        public async Task DeleteAsync(E entity)
        {
            dbSet.Remove(entity);
            await context.SaveChangesAsync();
        }

        public async Task DeleteRangeAsync(IEnumerable<E> entities)
        {
            var entityList = entities.ToList();
            if (entityList.Count == 0) return;

            dbSet.RemoveRange(entityList);
            await context.SaveChangesAsync();
        }

        public async Task DeleteRangeAsync(IEnumerable<string> entityIds)
        {
            var idList = entityIds?.ToList() ?? new List<string>();
            if (idList.Count == 0)
            {
                return;
            }

            var entitiesToDelete = await dbSet
                .Where(e => idList.Contains(e.Id))
                .ToListAsync();
            
            if (entitiesToDelete.Count > 0)
            {
                dbSet.RemoveRange(entitiesToDelete);
                await context.SaveChangesAsync();
            }
        }

        public void Update(E entity)
        {
            using (EncryptForWrite(entity))
            {
                StageUpdate(entity);
                context.SaveChanges();
            }
        }

        public async Task UpdateAsync(E entity)
        {
            using (EncryptForWrite(entity))
            {
                StageUpdate(entity);
                await context.SaveChangesAsync();
            }
        }

        public void UpdateRange(IEnumerable<E> entities)
        {
            var entityList = entities.ToList();

            using (EncryptForWriteRange(entityList))
            {
                foreach (var entity in entityList)
                {
                    StageUpdate(entity);
                }

                context.SaveChanges();
            }
        }

        public async Task UpdateRangeAsync(IEnumerable<E> entities)
        {
            var entityList = entities.ToList();

            using (EncryptForWriteRange(entityList))
            {
                foreach (var entity in entityList)
                {
                    StageUpdate(entity);
                }

                await context.SaveChangesAsync();
            }
        }

        /// <summary>
        /// Marks a single entity for update, tolerating the case where a different instance with the same
        /// key is already tracked.
        /// </summary>
        /// <remarks>
        /// Calling <c>DbSet.Update</c> when the context already tracks another instance of the same key throws.
        /// The range methods used to avoid that by clearing the whole change tracker, which also discarded
        /// unrelated pending changes elsewhere in the same unit of work. Copying onto the tracked instance
        /// resolves the conflict without touching anything else.
        /// </remarks>
        private void StageUpdate(E entity)
        {
            var tracked = context.ChangeTracker.Entries<E>()
                .FirstOrDefault(e => !ReferenceEquals(e.Entity, entity) && e.Entity.Id == entity.Id);

            if (tracked != null)
            {
                tracked.CurrentValues.SetValues(entity);
            }
            else
            {
                dbSet.Update(entity);
            }
        }

        public async Task UpsertAsync(E entity)
        {
            using (EncryptForWrite(entity))
            {
                if (string.IsNullOrEmpty(entity.Id))
                {
                    await dbSet.AddAsync(entity);
                }
                else
                {
                    dbSet.Update(entity);
                }

                await context.SaveChangesAsync();
            }
        }

        public async Task UpsertRangeAsync(IEnumerable<E> entities)
        {
            var entitiesList = entities.ToList();
            if (!entitiesList.Any()) return;

            var ids = entitiesList.Select(e => e.Id).Where(id => !string.IsNullOrEmpty(id)).ToList();
            var existingEntities = ids.Any() 
                ? await dbSet.Where(e => ids.Contains(e.Id)).ToListAsync()
                : new List<E>();
            
            var existingIds = existingEntities.Select(e => e.Id).ToHashSet();
            var newEntities = entitiesList.Where(e => string.IsNullOrEmpty(e.Id) || !existingIds.Contains(e.Id)).ToList();

            // Only the new entities are caller-owned instances that need their plaintext restored.
            // The existing ones are tracked instances loaded above, and are overwritten from the caller's values below.
            using (EncryptForWriteRange(newEntities))
            {
                // Process new entities
                foreach (var entity in newEntities)
                {
                    await dbSet.AddAsync(entity);
                }

                // Process existing entities
                foreach (var existingEntity in existingEntities)
                {
                    var updated = entitiesList.First(e => e.Id == existingEntity.Id);
                    context.Entry(existingEntity).CurrentValues.SetValues(updated);
                    ProcessEncryption(existingEntity, true);
                }

                await context.SaveChangesAsync();
            }
        }
    }
}
