using MongoDB.Driver;
using TStuff.Data.Mongo.Repositories.Base;
using TStuff.Data.Repositories.Abstractions;
using TStuff.Model.Data;

namespace TStuff.Data.Mongo.Repositories
{
    public class ReadOnlyMongoRepository<E> : BaseMongoRepository<E>, IReadOnlyRepository<E> where E : Entity
    {
        public ReadOnlyMongoRepository(IMongoDatabase database) : base(database)
        {
        }

        public IQueryable<E> GetAll()
        {
            return collection.AsQueryable();
        }

        public async Task<E?> GetByIdAsync(string id)
        {
            var cursor = await collection.FindAsync(e => e.Id == id);
            return await cursor.SingleOrDefaultAsync();
        }

        public async Task<IEnumerable<E>> GetByIdsAsync(IEnumerable<string> ids)
        {
            var filter = Builders<E>.Filter.In(e => e.Id, ids);
            var cursor = await collection.FindAsync(filter);
            return await cursor.ToListAsync();
        }
    }
}
