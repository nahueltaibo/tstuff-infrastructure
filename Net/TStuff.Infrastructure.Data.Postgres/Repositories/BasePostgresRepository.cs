using Microsoft.EntityFrameworkCore;
using System.Collections.Concurrent;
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

        // Cache encrypted properties per entity type to avoid repeated reflection
        private static readonly ConcurrentDictionary<Type, PropertyInfo[]> EncryptedPropertiesCache = new();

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

            // Get cached encrypted properties or discover them
            var encryptedProperties = GetEncryptedProperties();

            // Validate encryption service presence when needed
            if (encryptedProperties.Length > 0 && encryptionService == null)
            {
                var propertyNames = encryptedProperties.Select(p => p.Name);
                throw new ArgumentException(
                    $"IEncryptionService is required on the {typeof(E).Name} repository " +
                    $"because it has encrypted properties {string.Join(", ", propertyNames)}");
            }
        }

        private static PropertyInfo[] GetEncryptedProperties()
        {
            return EncryptedPropertiesCache.GetOrAdd(typeof(E), type =>
                type.GetProperties()
                    .Where(p => p.GetCustomAttribute<EncryptedAttribute>() != null)
                    .ToArray());
        }

        protected void ProcessEncryption(E entity, bool encrypt)
        {
            var encryptedProperties = GetEncryptedProperties();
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

        /// <summary>
        /// Encrypts the entity for persistence and restores the caller's plaintext when the scope is disposed.
        /// Every write must happen inside one of these scopes: encryption mutates the entity in place, so leaving
        /// ciphertext on the caller's instance would double-encrypt it the next time that same instance is saved.
        /// </summary>
        /// <remarks>
        /// Entities that were encrypted are detached on dispose. Restoring plaintext onto a tracked entity would
        /// otherwise leave it Modified against a ciphertext snapshot, and the next SaveChanges on the shared
        /// context would overwrite the stored ciphertext with plaintext.
        /// </remarks>
        protected IDisposable EncryptForWrite(E entity)
        {
            return new PlaintextRestoreScope(this, new[] { entity });
        }

        /// <inheritdoc cref="EncryptForWrite(E)"/>
        protected IDisposable EncryptForWriteRange(IEnumerable<E> entities)
        {
            return new PlaintextRestoreScope(this, entities);
        }

        private sealed class PlaintextRestoreScope : IDisposable
        {
            private readonly BasePostgresRepository<E> repository;
            private readonly PropertyInfo[] encryptedProperties;
            private readonly List<KeyValuePair<E, object?[]>> captured = new();

            public PlaintextRestoreScope(BasePostgresRepository<E> repository, IEnumerable<E> entities)
            {
                this.repository = repository;
                encryptedProperties = GetEncryptedProperties();

                // Nothing to capture or restore when this entity type has no encrypted properties.
                if (repository.encryptionService == null || encryptedProperties.Length == 0)
                {
                    return;
                }

                foreach (var entity in entities)
                {
                    var plaintext = encryptedProperties.Select(p => p.GetValue(entity)).ToArray();
                    captured.Add(new KeyValuePair<E, object?[]>(entity, plaintext));
                    repository.ProcessEncryption(entity, true);
                }
            }

            public void Dispose()
            {
                foreach (var entry in captured)
                {
                    // Stop tracking before restoring, so the restored plaintext is not picked up as a pending change.
                    var tracked = repository.context.ChangeTracker.Entries<E>()
                        .FirstOrDefault(e => ReferenceEquals(e.Entity, entry.Key));

                    if (tracked != null)
                    {
                        tracked.State = EntityState.Detached;
                    }

                    for (var i = 0; i < entry.Value.Length; i++)
                    {
                        encryptedProperties[i].SetValue(entry.Key, entry.Value[i]);
                    }
                }
            }
        }
    }
}
