using Microsoft.Extensions.Logging;
using MongoDB.Driver;

namespace TStuff.Data.Mongo.Migrations
{
    public class MigrationRunner
    {
        private readonly IMongoDatabase _database;
        private readonly ILogger<MigrationRunner> _logger;
        private readonly IEnumerable<IMigration> _migrations;

        public MigrationRunner(
            IMongoDatabase database,
            ILogger<MigrationRunner> logger,
            IEnumerable<IMigration> migrations)
        {
            _database = database;
            _logger = logger;
            _migrations = migrations;
        }

        public async Task RunMigrationsAsync()
        {
            // Validate migrations versions before executing any
            var duplicateVersionGroups = _migrations
                .GroupBy(m => m.Version)
                .Where(g => g.Count() > 1)
                .Select(g => new
                {
                    Version = g.Key,
                    MigrationNames = g.Select(m => m.Name).ToList()
                })
                .ToList();

            if (duplicateVersionGroups.Any())
            {
                var duplicatesInfo = string.Join(
                    Environment.NewLine,
                    duplicateVersionGroups.Select(g =>
                        $"Version {g.Version}: {string.Join(", ", g.MigrationNames)}")
                );
                throw new InvalidOperationException(
                    $"Found migrations with duplicate versions:{Environment.NewLine}{duplicatesInfo}");
            }

            var historyCollection = _database.GetCollection<MigrationHistory>("migration-history");

            // Create index for migration history if it doesn't exist
            var indexKeysDefinition = Builders<MigrationHistory>.IndexKeys.Ascending(mh => mh.Name);
            await historyCollection.Indexes.CreateOneAsync(new CreateIndexModel<MigrationHistory>(indexKeysDefinition));

            foreach (var migration in _migrations.OrderBy(m => m.Version))
            {
                var migrationHistory = await historyCollection
                    .Find(h => h.Name == migration.Name)
                    .FirstOrDefaultAsync();

                if (migrationHistory != null)
                {
                    _logger.LogInformation("Migration {Version} - {Name} already executed", migration.Version, migration.Name);
                    continue;
                }

                _logger.LogInformation("Executing migration {Version} - {Name} ", migration.Version, migration.Name);

                try
                {
                    await migration.ExecuteAsync();

                    await historyCollection.InsertOneAsync(new MigrationHistory
                    {
                        Name = migration.Name,
                        Version = migration.Version,
                        ExecutedAt = DateTime.UtcNow
                    });

                    _logger.LogInformation("Migration {Version} - {Name} completed successfully", migration.Version, migration.Name);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error executing migration {Version} - {Name} ", migration.Version, migration.Name);
                    throw;
                }
            }
        }
    }
}