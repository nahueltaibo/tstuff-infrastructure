using MongoDB.Driver;
using TStuff.Model.Attributes;
using TStuff.Model.Data;

namespace TStuff.Data.Mongo.Repositories.Base
{
    public abstract class BaseMongoRepository<E> where E : Entity
    {
        protected readonly IMongoCollection<E> collection;

        protected BaseMongoRepository(IMongoDatabase database)
        {
            var attribute = typeof(E).GetCustomAttributes(typeof(StoredInAttribute), true)
                .FirstOrDefault() as StoredInAttribute;

            if (attribute is null)
            {
                throw new InvalidOperationException(
                    $"The entity of type {typeof(E).Name} does not have a StoredInAttribute. " +
                    "This is needed to determine the collection name.");
            }

            collection = database.GetCollection<E>(attribute.Name);
        }
    }
}