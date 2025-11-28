using EFCore.BulkExtensions;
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

            // Use BulkExtensions for better performance
            await context.BulkDeleteAsync(entityList);
        }

        public async Task DeleteRangeAsync(IEnumerable<string> entityIds)
        {
            if (entityIds == null || !entityIds.Any())
            {
                return;
            }

            var entitiesToDelete = await dbSet
                .Where(e => entityIds.Contains(e.Id))
                .ToListAsync();
            
            if (entitiesToDelete.Count > 0)
            {
                await context.BulkDeleteAsync(entitiesToDelete);
            }
        }

        public void Update(E entity)
        {
            ProcessEncryption(entity, true);
            dbSet.Update(entity);
            context.SaveChanges();
        }

        public async Task UpdateAsync(E entity)
        {
            ProcessEncryption(entity, true);
            dbSet.Update(entity);
            await context.SaveChangesAsync();
        }

        public void UpdateRange(IEnumerable<E> entities)
        {
            var currentTime = DateTime.UtcNow;
            foreach (var entity in entities)
            {
                entity.UpdatedOn = currentTime;
                ProcessEncryption(entity, true);
            }
            
            // Note: BulkUpdate bypasses SaveChanges, so we must set UpdatedOn manually
            context.BulkUpdate(entities.ToList());
        }

        public async Task UpdateRangeAsync(IEnumerable<E> entities)
        {
            var currentTime = DateTime.UtcNow;
            foreach (var entity in entities)
            {
                entity.UpdatedOn = currentTime;
                ProcessEncryption(entity, true);
            }
            
            // Note: BulkUpdateAsync bypasses SaveChanges, so we must set UpdatedOn manually
            await context.BulkUpdateAsync(entities.ToList());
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
            var currentTime = DateTime.UtcNow;
            var entityList = entities.ToList();
            
            var newEntities = entityList.Where(e => string.IsNullOrEmpty(e.Id)).ToList();
            var existingEntities = entityList.Where(e => !string.IsNullOrEmpty(e.Id)).ToList();

            foreach (var entity in newEntities)
            {
                entity.CreatedOn = currentTime;
                entity.UpdatedOn = currentTime;
                ProcessEncryption(entity, true);
            }

            foreach (var entity in existingEntities)
            {
                entity.UpdatedOn = currentTime;
                ProcessEncryption(entity, true);
            }

            // Note: Bulk operations bypass SaveChanges, so we must set timestamps manually
            if (newEntities.Any())
            {
                await context.BulkInsertAsync(newEntities);
            }
            
            if (existingEntities.Any())
            {
                await context.BulkUpdateAsync(existingEntities);
            }
        }
    }
}
