using MongoDB.Driver;
using TStuff.Data.Mongo.Repositories.Base;
using TStuff.Data.Repositories.Abstractions;
using TStuff.Model.Data;

namespace TStuff.Data.Mongo.Repositories
{
    public class MongoEntityInserter<E> : BaseMongoRepository<E>, IEntityInserter<E>
        where E : Entity
    {
        public MongoEntityInserter(IMongoDatabase database) : base(database)
        {
        }

        public async Task AddAsync(E entity)
        {
            SetTimestamps(entity);
            await collection.InsertOneAsync(entity);
        }

        public async Task AddRangeAsync(IEnumerable<E> entities)
        {
            var entitiesList = entities.ToList();
            if (!entitiesList.Any())
            {
                return;
            }

            SetTimestamps(entitiesList);
            await collection.InsertManyAsync(entitiesList);
        }

        private static void SetTimestamps(E entity)
        {
            var currentTime = DateTime.UtcNow;
            entity.CreatedOn = currentTime;
            entity.UpdatedOn = currentTime;
        }

        private static void SetTimestamps(IEnumerable<E> entities)
        {
            var currentTime = DateTime.UtcNow;
            foreach (var entity in entities)
            {
                entity.CreatedOn = currentTime;
                entity.UpdatedOn = currentTime;
            }
        }
    }
}