using MongoDB.Bson;
using MongoDB.Driver;
using TStuff.Data.Mongo.Repositories.Base;
using TStuff.Data.Repositories.Abstractions;
using TStuff.Model.Data;
using TStuff.Model.Exceptions;

namespace TStuff.Data.Mongo.Repositories
{
    public class MongoUpdateRepository<E> : BaseMongoRepository<E>, IUpdateRepository<E>
        where E : Entity
    {
        public MongoUpdateRepository(IMongoDatabase database) : base(database)
        {
        }

        public async Task UpdateAsync(E entity)
        {
            entity.UpdatedOn = DateTime.UtcNow;
            var result = await collection.ReplaceOneAsync(
                e => e.Id == entity.Id, 
                entity,
                new ReplaceOptions { IsUpsert = false }
            );

            if (result.MatchedCount == 0)
            {
                throw new NotFoundException(typeof(E).Name, entity.Id);
            }
        }

        public async Task UpdateRangeAsync(IEnumerable<E> entities)
        {
            var entitiesList = entities.ToList();
            if (!entitiesList.Any())
            {
                return;
            }

            var bulkOperations = CreateBulkOperations(entitiesList);
            var result = await collection.BulkWriteAsync(bulkOperations, new BulkWriteOptions { IsOrdered = false });

            if (result.MatchedCount != entitiesList.Count)
            {
                throw new NotFoundException(typeof(E).Name, entitiesList.Select(e => e.Id));
            }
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