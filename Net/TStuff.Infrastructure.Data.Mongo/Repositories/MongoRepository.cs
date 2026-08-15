using MongoDB.Bson;
using MongoDB.Driver;
using TStuff.Application.Abstractions.Services;
using TStuff.Application.Abstractions.Data.Repositories;
using TStuff.Domain.Entities;

namespace TStuff.Infrastructure.Data.Mongo.Repositories
{
    public class MongoRepository<E> : ReadOnlyMongoRepository<E>, IRepository<E> where E : Entity
    {
        public MongoRepository(IMongoDatabase database, IEncryptionService? encryptionService = null)
            : base(database, encryptionService)
        {
        }

        public void Add(E entity)
        {
            var currentTime = DateTime.UtcNow;
            entity.CreatedOn = currentTime;
            entity.UpdatedOn = currentTime;

            using (EncryptForWrite(entity))
            {
                collection.InsertOne(entity);
            }
        }

        public async Task AddAsync(E entity)
        {
            var currentTime = DateTime.UtcNow;
            entity.CreatedOn = currentTime;
            entity.UpdatedOn = currentTime;

            using (EncryptForWrite(entity))
            {
                await collection.InsertOneAsync(entity);
            }
        }

        public void AddRange(IEnumerable<E> entities)
        {
            var entityList = entities.ToList();
            var currentTime = DateTime.UtcNow;
            foreach (var entity in entityList)
            {
                entity.CreatedOn = currentTime;
                entity.UpdatedOn = currentTime;
            }

            using (EncryptForWriteRange(entityList))
            {
                collection.InsertMany(entityList);
            }
        }

        public async Task AddRangeAsync(IEnumerable<E> entities)
        {
            var entityList = entities.ToList();
            var currentTime = DateTime.UtcNow;
            foreach (var entity in entityList)
            {
                entity.CreatedOn = currentTime;
                entity.UpdatedOn = currentTime;
            }

            using (EncryptForWriteRange(entityList))
            {
                await collection.InsertManyAsync(entityList);
            }
        }

        public void Delete(E entity)
        {
            collection.DeleteOne(e => e.Id == entity.Id);
        }

        public async Task DeleteAsync(E entity)
        {
            await collection.DeleteOneAsync(e => e.Id == entity.Id);
        }

        public async Task DeleteRangeAsync(IEnumerable<E> entities)
        {
            var ids = entities.Select(e => e.Id);
            await this.DeleteRangeAsync(ids);
        }

        public async Task DeleteRangeAsync(IEnumerable<string> entityIds)
        {
            if (entityIds == null || !entityIds.Any())
            {
                return;
            }

            var filter = Builders<E>.Filter.In(p => p.Id, entityIds);
            await collection.DeleteManyAsync(filter);
        }

        public void Update(E entity)
        {
            entity.UpdatedOn = DateTime.UtcNow;

            using (EncryptForWrite(entity))
            {
                collection.ReplaceOne(e => e.Id == entity.Id, entity);
            }
        }

        public async Task UpdateAsync(E entity)
        {
            entity.UpdatedOn = DateTime.UtcNow;

            using (EncryptForWrite(entity))
            {
                await collection.ReplaceOneAsync(e => e.Id == entity.Id, entity);
            }
        }

        public void UpdateRange(IEnumerable<E> entities)
        {
            var entityList = entities.ToList();
            var currentTime = DateTime.UtcNow;
            foreach (var entity in entityList)
            {
                entity.UpdatedOn = currentTime;
            }

            using (EncryptForWriteRange(entityList))
            {
                var bulkWriteModels = BuildReplacements(entityList);
                var bulkWriteOptions = new BulkWriteOptions { IsOrdered = false };
                collection.BulkWrite(bulkWriteModels, bulkWriteOptions);
            }
        }

        public async Task UpdateRangeAsync(IEnumerable<E> entities)
        {
            var entityList = entities.ToList();
            var currentTime = DateTime.UtcNow;
            foreach (var entity in entityList)
            {
                entity.UpdatedOn = currentTime;
            }

            using (EncryptForWriteRange(entityList))
            {
                var bulkWriteModels = BuildReplacements(entityList);
                var bulkWriteOptions = new BulkWriteOptions { IsOrdered = false };
                await collection.BulkWriteAsync(bulkWriteModels, bulkWriteOptions);
            }
        }

        private static List<ReplaceOneModel<E>> BuildReplacements(IEnumerable<E> entities)
        {
            return entities
                .Select(entity =>
                {
                    var filter = Builders<E>.Filter.Eq("_id", new ObjectId(entity.Id));
                    return new ReplaceOneModel<E>(filter, entity) { IsUpsert = false };
                })
                .ToList();
        }

        public async Task UpsertAsync(E entity)
        {
            // If entity has no ID, it's new - insert it
            if (string.IsNullOrEmpty(entity.Id))
            {
                await AddAsync(entity);
            }
            else
            {
                // Entity has ID - update it
                await UpdateAsync(entity);
            }
        }

        public async Task UpsertRangeAsync(IEnumerable<E> entities)
        {
            var entitiesList = entities.ToList();

            // Separate entities by whether they have an ID or not
            var newEntities = entitiesList.Where(e => string.IsNullOrEmpty(e.Id)).ToList();
            var existingEntities = entitiesList.Where(e => !string.IsNullOrEmpty(e.Id)).ToList();

            // Insert new entities
            if (newEntities.Any())
            {
                await AddRangeAsync(newEntities);
            }

            // Update existing entities
            if (existingEntities.Any())
            {
                await UpdateRangeAsync(existingEntities);
            }
        }
    }
}
