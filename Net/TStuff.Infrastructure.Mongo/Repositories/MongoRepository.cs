using MongoDB.Bson;
using MongoDB.Driver;
using TStuff.Application.Abstractions.Services;
using TStuff.Application.Abstractions.Repositories;
using TStuff.Domain.Entities;

namespace TStuff.Infrastructure.Mongo.Repositories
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
            ProcessEncryption(entity, true);
            collection.InsertOne(entity);
        }

        public async Task AddAsync(E entity)
        {
            var currentTime = DateTime.UtcNow;
            entity.CreatedOn = currentTime;
            entity.UpdatedOn = currentTime;
            ProcessEncryption(entity, true);
            await collection.InsertOneAsync(entity);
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
            collection.InsertMany(entities);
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
            await collection.InsertManyAsync(entities);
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
            var filter = Builders<E>.Filter.In(e => e.Id, ids);
            await collection.DeleteManyAsync(filter);
        }

        public void Update(E entity)
        {
            entity.UpdatedOn = DateTime.UtcNow;
            ProcessEncryption(entity, true);
            collection.ReplaceOne(e => e.Id == entity.Id, entity);
        }

        public async Task UpdateAsync(E entity)
        {
            entity.UpdatedOn = DateTime.UtcNow;
            ProcessEncryption(entity, true);
            await collection.ReplaceOneAsync(e => e.Id == entity.Id, entity);
        }

        public void UpdateRange(IEnumerable<E> entities)
        {
            var bulkWriteModels = new List<ReplaceOneModel<E>>();

            var currentTime = DateTime.UtcNow;
            foreach (var entity in entities)
            {
                entity.UpdatedOn = currentTime;
                ProcessEncryption(entity, true);
                var filter = Builders<E>.Filter.Eq("_id", new ObjectId(entity.Id));
                var replacement = new ReplaceOneModel<E>(filter, entity) { IsUpsert = false };
                bulkWriteModels.Add(replacement);
            }

            var bulkWriteOptions = new BulkWriteOptions { IsOrdered = false };
            collection.BulkWrite(bulkWriteModels, bulkWriteOptions);
        }

        public async Task UpdateRangeAsync(IEnumerable<E> entities)
        {
            var bulkWriteModels = new List<ReplaceOneModel<E>>();

            var currentTime = DateTime.UtcNow;
            foreach (var entity in entities)
            {
                entity.UpdatedOn = currentTime;
                ProcessEncryption(entity, true);
                var filter = Builders<E>.Filter.Eq("_id", new ObjectId(entity.Id));
                var replacement = new ReplaceOneModel<E>(filter, entity) { IsUpsert = false };
                bulkWriteModels.Add(replacement);
            }

            var bulkWriteOptions = new BulkWriteOptions { IsOrdered = false };
            await collection.BulkWriteAsync(bulkWriteModels, bulkWriteOptions);
        }
    }
}
