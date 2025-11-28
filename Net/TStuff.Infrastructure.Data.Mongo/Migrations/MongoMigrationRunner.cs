using MongoDB.Driver;
using Microsoft.Extensions.Logging;
using MongoDB.Bson;

namespace TStuff.Infrastructure.Data.Mongo.Migrations
{
    public class MongoMigrationRunner
    {
        private readonly IMongoDatabase _database;
        private readonly ILogger<MongoMigrationRunner> _logger;
        private readonly IEnumerable<IMigration> _migrations;
        private const string MigrationsCollection = "__migrations";

        public MongoMigrationRunner(
            IMongoDatabase database,
            ILogger<MongoMigrationRunner> logger,
            IEnumerable<IMigration> migrations)
        {
            _database = database;
            _logger = logger;
            _migrations = migrations.OrderBy(m => m.Version);
        }

        public async Task RunMigrationsAsync()
        {
            var collection = _database.GetCollection<MigrationHistory>(MigrationsCollection);
            
            // Create collection if it doesn't exist
            if (!await CollectionExists(MigrationsCollection))
            {
                await _database.CreateCollectionAsync(MigrationsCollection);
            }

            var appliedMigrations = await collection
                .Find(_ => true)
                .ToListAsync();

            foreach (var migration in _migrations)
            {
                if (!appliedMigrations.Any(m => m.Version == migration.Version))
                {
                    _logger.LogInformation(
                        "Applying migration {Version}: {Description}", 
                        migration.Version, 
                        migration.Description);

                    await migration.UpAsync(_database);

                    await collection.InsertOneAsync(new MigrationHistory
                    {
                        Version = migration.Version,
                        Description = migration.Description,
                        AppliedAt = DateTime.UtcNow
                    });
                }
            }
        }

        private async Task<bool> CollectionExists(string collectionName)
        {
            var collections = await _database
                .ListCollectionNames()
                .ToListAsync();
            
            return collections.Contains(collectionName);
        }
    }

    public class MigrationHistory
    {
        public ObjectId Id { get; set; }
        public int Version { get; set; }
        public string Description { get; set; }
        public DateTime AppliedAt { get; set; }
    }
} 
