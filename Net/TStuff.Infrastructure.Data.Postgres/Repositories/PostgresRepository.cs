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
            ProcessEncryption(entity, true);
            dbSet.Add(entity);
            context.SaveChanges();
        }

        public async Task AddAsync(E entity)
        {
            ProcessEncryption(entity, true);
            await dbSet.AddAsync(entity);
            await context.SaveChangesAsync();
        }

        public void AddRange(IEnumerable<E> entities)
        {
            foreach (var entity in entities)
            {
                ProcessEncryption(entity, true);
            }
            
            // Note: This calls SaveChanges, which automatically sets timestamps
            dbSet.AddRange(entities);
            context.SaveChanges();
        }

        public async Task AddRangeAsync(IEnumerable<E> entities)
        {
            foreach (var entity in entities)
            {
                ProcessEncryption(entity, true);
            }
            
            // Note: This calls SaveChangesAsync, which automatically sets timestamps
            await dbSet.AddRangeAsync(entities);
            await context.SaveChangesAsync();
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
            ProcessEncryption(entity, true);
            
            // Check if entity is already tracked
            var trackedEntity = context.ChangeTracker.Entries<E>()
                .FirstOrDefault(e => e.Entity.Id == entity.Id);
            
            if (trackedEntity != null)
            {
                // Entity is already tracked, update its values
                context.Entry(trackedEntity.Entity).CurrentValues.SetValues(entity);
            }
            else
            {
                // Entity is not tracked, attach and mark as modified
                dbSet.Update(entity);
            }
            
            context.SaveChanges();
        }

        public async Task UpdateAsync(E entity)
        {
            ProcessEncryption(entity, true);
            
            // Check if entity is already tracked
            var trackedEntity = context.ChangeTracker.Entries<E>()
                .FirstOrDefault(e => e.Entity.Id == entity.Id);
            
            if (trackedEntity != null)
            {
                // Entity is already tracked, update its values
                context.Entry(trackedEntity.Entity).CurrentValues.SetValues(entity);
            }
            else
            {
                // Entity is not tracked, attach and mark as modified
                dbSet.Update(entity);
            }
            
            await context.SaveChangesAsync();
        }

        public void UpdateRange(IEnumerable<E> entities)
        {
            // Clear change tracker to avoid conflicts with entities loaded with navigation properties
            context.ChangeTracker.Clear();
            
            foreach (var entity in entities)
            {
                ProcessEncryption(entity, true);
                dbSet.Update(entity);
            }
            
            context.SaveChanges();
        }

        public async Task UpdateRangeAsync(IEnumerable<E> entities)
        {
            // Clear change tracker to avoid conflicts with entities loaded with navigation properties
            context.ChangeTracker.Clear();
            
            foreach (var entity in entities)
            {
                ProcessEncryption(entity, true);
                dbSet.Update(entity);
            }
            
            await context.SaveChangesAsync();
        }

        public async Task UpsertAsync(E entity)
        {
            ProcessEncryption(entity, true);
            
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

            // Process new entities
            foreach (var entity in newEntities)
            {
                ProcessEncryption(entity, true);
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
