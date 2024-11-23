using MongoDB.Driver;
using TStuff.Data.Mongo.Repositories.Base;
using TStuff.Data.Repositories.Abstractions;
using TStuff.Model.Data;

namespace TStuff.Data.Mongo.Repositories
{
    public class MongoEntityQuery<E> : BaseMongoRepository<E>, IEntityQuery<E> 
        where E : Entity
    {
        public MongoEntityQuery(IMongoDatabase database) : base(database)
        {
        }

        public IQueryable<E> GetAll()
        {
            return collection.AsQueryable();
        }
    }
} 