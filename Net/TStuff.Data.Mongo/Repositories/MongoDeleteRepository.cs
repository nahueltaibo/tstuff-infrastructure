using MongoDB.Driver;
using TStuff.Data.Mongo.Repositories.Base;
using TStuff.Data.Repositories.Abstractions;
using TStuff.Model.Data;

namespace TStuff.Data.Mongo.Repositories
{
    public class MongoDeleteRepository<E> : BaseMongoRepository<E>, IDeleteRepository<E> 
        where E : Entity
    {
        public MongoDeleteRepository(IMongoDatabase database) : base(database)
        {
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
    }
} 