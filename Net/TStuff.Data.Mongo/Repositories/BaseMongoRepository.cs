using MongoDB.Driver;
using TStuff.Model.Attributes;
using TStuff.Model.Data;

namespace TStuff.Data.Mongo.Repositories
{
    /// <summary>
    /// Implements the basic functionality for a Mongo Repository that handles the collection of entities of type E.
    /// </summary>
    /// <typeparam name="E"></typeparam>
    public class BaseMongoRepository<E> where E : Entity
    {
        protected readonly IMongoCollection<E> collection;

        public BaseMongoRepository(IMongoDatabase database)
        {
            var attribute = typeof(E).GetCustomAttributes(typeof(StoredInAttribute), true).FirstOrDefault() as StoredInAttribute;

            if (attribute is null)
            {
                throw new InvalidOperationException($"The entity of type {typeof(E).Name} does not have a StoredInAttribute.\nThis is needed to determine the name of the collection that stores the entities");
            }

            collection = database.GetCollection<E>(attribute.Name);
        }
    }
}