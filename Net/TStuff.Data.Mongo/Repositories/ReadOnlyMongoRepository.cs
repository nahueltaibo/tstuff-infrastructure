using MongoDB.Driver;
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

        public E? GetById(string id)
        {
            return collection.FindSync(e => e.Id == id).SingleOrDefault();
        }

        public async Task<E?> GetByIdAsync(string id)
        {
            var cursor = await collection.FindAsync(e => e.Id == id);
            return await cursor.SingleOrDefaultAsync();
        }

        public IEnumerable<E> GetByIds(IEnumerable<string> ids)
        {
            var filter = Builders<E>.Filter.In(e => e.Id, ids);
            var cursor = collection.Find(filter);
            return cursor.ToList();
        }

        public async Task<IEnumerable<E>> GetByIdsAsync(IEnumerable<string> ids)
        {
            var filter = Builders<E>.Filter.In(e => e.Id, ids);
            var cursor = await collection.FindAsync(filter);
            return await cursor.ToListAsync();
        }
    }
}
