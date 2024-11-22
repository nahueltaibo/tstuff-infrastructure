using MongoDB.Driver;
using TStuff.Data.Mongo.Repositories.Base;
using TStuff.Data.Repositories.Abstractions;
using TStuff.Model.Data;

namespace TStuff.Data.Mongo.Repositories
{
    public class MongoGetRepository<E> : BaseMongoRepository<E>, IReadRepository<E>
        where E : Entity
    {
        public MongoGetRepository(IMongoDatabase database) : base(database)
        {
        }

        public async Task<E?> ReadByIdAsync(string id)
        {
            var cursor = await collection.FindAsync(e => e.Id == id);
            return await cursor.SingleOrDefaultAsync();
        }

        public async Task<IEnumerable<E>> ReadByIdsAsync(IEnumerable<string> ids)
        {
            var filter = Builders<E>.Filter.In(e => e.Id, ids);
            var cursor = await collection.FindAsync(filter);
            return await cursor.ToListAsync();
        }
    }
}