using MongoDB.Driver;
using TStuff.Application.Abstractions.Services;
using TStuff.Application.Abstractions.Repositories;
using TStuff.Domain.Entities;

namespace TStuff.Infrastructure.Mongo.Repositories
{
    public class ReadOnlyMongoRepository<E> : BaseMongoRepository<E>, IReadOnlyRepository<E> where E : Entity
    {
        public ReadOnlyMongoRepository(IMongoDatabase database, IEncryptionService? encryptionService = null) 
            : base(database, encryptionService)
        {
        }

        public IQueryable<E> GetAll()
        {
            var results = collection.AsQueryable().ToList();
            results.ForEach(e => ProcessEncryption(e, false));
            return results.AsQueryable();
        }

        public E? GetById(string id)
        {
            var result = collection.FindSync(e => e.Id == id).SingleOrDefault();
            if (result != null) ProcessEncryption(result, false);
            return result;
        }

        public async Task<E?> GetByIdAsync(string id)
        {
            var cursor = await collection.FindAsync(e => e.Id == id);
            var result = await cursor.SingleOrDefaultAsync();
            if (result != null) ProcessEncryption(result, false);
            return result;
        }

        public IEnumerable<E> GetByIds(IEnumerable<string> ids)
        {
            var filter = Builders<E>.Filter.In(e => e.Id, ids);
            var cursor = collection.Find(filter);
            var results = cursor.ToList();
            results.ForEach(e => ProcessEncryption(e, false));
            return results;
        }

        public async Task<IEnumerable<E>> GetByIdsAsync(IEnumerable<string> ids)
        {
            var filter = Builders<E>.Filter.In(e => e.Id, ids);
            var cursor = await collection.FindAsync(filter);
            var results = await cursor.ToListAsync();
            results.ForEach(e => ProcessEncryption(e, false));
            return results;
        }
    }
}
