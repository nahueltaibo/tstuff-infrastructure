using MongoDB.Driver;
using System.Reflection;
using TStuff.Application.Abstractions.Services;
using TStuff.Domain.Attributes;
using TStuff.Domain.Entities;

namespace TStuff.Infrastructure.Data.Mongo.Repositories
{
    /// <summary>
    /// Implements the basic functionality for a Mongo Repository that handles the collection of entities of type E.
    /// </summary>
    /// <typeparam name="E"></typeparam>
    public class BaseMongoRepository<E> where E : Entity
    {
        protected readonly IMongoCollection<E> collection;
        protected readonly IEncryptionService? encryptionService;
        private readonly PropertyInfo[] encryptedProperties;

        public BaseMongoRepository(IMongoDatabase database, IEncryptionService? encryptionService = null)
        {
            this.encryptionService = encryptionService;

            var attribute = typeof(E).GetCustomAttributes(typeof(StoredInAttribute), true).FirstOrDefault() as StoredInAttribute;
            if (attribute is null)
            {
                throw new InvalidOperationException($"The entity of type {typeof(E).Name} does not have a StoredInAttribute.\nThis is needed to determine the name of the collection that stores the entities");
            }

            collection = database.GetCollection<E>(attribute.Name);

            // Get all properties marked with EncryptedAttribute
            encryptedProperties = typeof(E).GetProperties()
                .Where(p => p.GetCustomAttribute<EncryptedAttribute>() != null)
                .ToArray();

            // Validate encryption service presence when needed
            if (encryptedProperties.Length > 0 && encryptionService == null)
            {
                var propertyNames = encryptedProperties.Select(p => p.Name);
                throw new ArgumentException($"IEncryptionService is required on the {typeof(E).Name} repository because it has encrypted properties {string.Join(", ", propertyNames)}");
            }
        }

        protected void ProcessEncryption(E entity, bool encrypt)
        {
            if (encryptionService == null || encryptedProperties.Length == 0)
                return;

            foreach (var prop in encryptedProperties)
            {
                var value = prop.GetValue(entity)?.ToString();
                if (value == null) continue;

                var processedValue = encrypt ?
                    encryptionService.Encrypt(value) :
                    encryptionService.Decrypt(value);

                prop.SetValue(entity, processedValue);
            }
        }
    }
}
