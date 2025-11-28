using Microsoft.EntityFrameworkCore;
using System.Reflection;
using TStuff.Application.Abstractions.Services;
using TStuff.Domain.Attributes;
using TStuff.Domain.Entities;
using TStuff.Infrastructure.Data.Postgres.Configuration;

namespace TStuff.Infrastructure.Data.Postgres.Repositories
{
    /// <summary>
    /// Implements the basic functionality for a Postgres Repository that handles entities of type E.
    /// </summary>
    /// <typeparam name="E">Entity type that inherits from Entity</typeparam>
    public class BasePostgresRepository<E> where E : Entity
    {
        protected readonly TStuffDbContext context;
        protected readonly DbSet<E> dbSet;
        protected readonly IEncryptionService? encryptionService;
        protected readonly bool useTracking;
        private readonly PropertyInfo[] encryptedProperties;

        public BasePostgresRepository(
            TStuffDbContext context, 
            IEncryptionService? encryptionService = null,
            bool useTracking = false)
        {
            this.context = context;
            this.encryptionService = encryptionService;
            this.useTracking = useTracking;
            
            // Get or create DbSet for this entity type
            dbSet = context.Set<E>();

            // Get all properties marked with EncryptedAttribute
            encryptedProperties = typeof(E).GetProperties()
                .Where(p => p.GetCustomAttribute<EncryptedAttribute>() != null)
                .ToArray();

            // Validate encryption service presence when needed
            if (encryptedProperties.Length > 0 && encryptionService == null)
            {
                var propertyNames = encryptedProperties.Select(p => p.Name);
                throw new ArgumentException(
                    $"IEncryptionService is required on the {typeof(E).Name} repository " +
                    $"because it has encrypted properties {string.Join(", ", propertyNames)}");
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

        protected IQueryable<E> GetQueryable()
        {
            return useTracking ? dbSet.AsQueryable() : dbSet.AsNoTracking();
        }
    }
}
