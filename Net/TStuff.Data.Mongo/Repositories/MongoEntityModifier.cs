using MongoDB.Bson;
using MongoDB.Driver;
using TStuff.Data.Mongo.Repositories.Base;
using TStuff.Data.Repositories.Abstractions;
using TStuff.Model.Data;

namespace TStuff.Data.Mongo.Repositories
{
    public class MongoEntityModifier<E> : BaseMongoRepository<E>, IEntityModifier<E>
        where E : Entity
    {
        public MongoEntityModifier(IMongoDatabase database) : base(database)
        {
        }

        public async Task UpdateAsync(E entity)
        {
            entity.UpdatedOn = DateTime.UtcNow;
            await collection.ReplaceOneAsync(e => e.Id == entity.Id, entity);
        }

        public async Task UpdateRangeAsync(IEnumerable<E> entities)
        {
            var bulkOperations = CreateBulkOperations(entities);
            await collection.BulkWriteAsync(bulkOperations, new BulkWriteOptions { IsOrdered = false });
        }

        private static List<WriteModel<E>> CreateBulkOperations(IEnumerable<E> entities)
        {
            var currentTime = DateTime.UtcNow;
            return entities.Select(entity =>
            {
                entity.UpdatedOn = currentTime;
                var filter = Builders<E>.Filter.Eq("_id", new ObjectId(entity.Id));
                return new ReplaceOneModel<E>(filter, entity) { IsUpsert = false } as WriteModel<E>;
            }).ToList();
        }
    }
}