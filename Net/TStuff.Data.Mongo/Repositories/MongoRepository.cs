using MongoDB.Bson;
using MongoDB.Driver;
using TStuff.Data.Repositories.Abstractions;
using TStuff.Model.Data;

namespace TStuff.Data.Mongo.Repositories
{
    public class MongoRepository<E> : ReadOnlyMongoRepository<E>, IRepository<E> where E : Entity
    {
        public MongoRepository(IMongoDatabase database) : base(database)
        {
        }

        public async Task AddAsync(E entity)
        {
            var currentTime = DateTime.UtcNow;
            entity.CreatedOn = currentTime;
            entity.UpdatedOn = currentTime;
            await collection.InsertOneAsync(entity);
        }

        public async Task AddRangeAsync(IEnumerable<E> entities)
        {
            var currentTime = DateTime.UtcNow;
            foreach (var entity in entities)
            {
                entity.CreatedOn = currentTime;
                entity.UpdatedOn = currentTime;
            }
            await collection.InsertManyAsync(entities);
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

        public async Task UpdateAsync(E entity)
        {
            entity.UpdatedOn = DateTime.UtcNow;
            await collection.ReplaceOneAsync(e => e.Id == entity.Id, entity);
        }

        public async Task UpdateRangeAsync(IEnumerable<E> entities)
        {
            var bulkWriteModels = new List<ReplaceOneModel<E>>();

            var currentTime = DateTime.UtcNow;
            foreach (var entity in entities)
            {
                entity.UpdatedOn = currentTime;
                var filter = Builders<E>.Filter.Eq("_id", new ObjectId(entity.Id));
                var replacement = new ReplaceOneModel<E>(filter, entity) { IsUpsert = false };
                bulkWriteModels.Add(replacement);
            }

            var bulkWriteOptions = new BulkWriteOptions { IsOrdered = false };
            await collection.BulkWriteAsync(bulkWriteModels, bulkWriteOptions);
        }
    }
}
