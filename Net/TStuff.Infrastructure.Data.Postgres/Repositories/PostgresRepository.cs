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
            var currentTime = DateTime.UtcNow;
            entity.CreatedOn = currentTime;
            entity.UpdatedOn = currentTime;
            ProcessEncryption(entity, true);
            dbSet.Add(entity);
            context.SaveChanges();
        }

        public async Task AddAsync(E entity)
        {
            var currentTime = DateTime.UtcNow;
            entity.CreatedOn = currentTime;
            entity.UpdatedOn = currentTime;
            ProcessEncryption(entity, true);
            await dbSet.AddAsync(entity);
            await context.SaveChangesAsync();
        }

        public void AddRange(IEnumerable<E> entities)
        {
            var currentTime = DateTime.UtcNow;
            foreach (var entity in entities)
            {
                entity.CreatedOn = currentTime;
                entity.UpdatedOn = currentTime;
                ProcessEncryption(entity, true);
            }
            
            // TODO: Use BulkExtensions once we figure out the UUID column config
            dbSet.AddRange(entities);
            context.SaveChanges();
        }

        public async Task AddRangeAsync(IEnumerable<E> entities)
        {
            var currentTime = DateTime.UtcNow;
            foreach (var entity in entities)
            {
                entity.CreatedOn = currentTime;
                entity.UpdatedOn = currentTime;
                ProcessEncryption(entity, true);
            }
            
            // TODO: Use BulkExtensions once we figure out the UUID column config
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
            entity.UpdatedOn = DateTime.UtcNow;
            ProcessEncryption(entity, true);
            dbSet.Update(entity);
            context.SaveChanges();
        }

        public async Task UpdateAsync(E entity)
        {
            entity.UpdatedOn = DateTime.UtcNow;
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
            
            // Use BulkExtensions for better performance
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
            
            // Use BulkExtensions for better performance
            await context.BulkUpdateAsync(entities.ToList());
        }

        public async Task UpsertAsync(E entity)
        {
            var currentTime = DateTime.UtcNow;
            if (string.IsNullOrEmpty(entity.Id))
            {
                entity.CreatedOn = currentTime;
                entity.UpdatedOn = currentTime;
                ProcessEncryption(entity, true);
                await dbSet.AddAsync(entity);
            }
            else
            {
                entity.UpdatedOn = currentTime;
                ProcessEncryption(entity, true);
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
