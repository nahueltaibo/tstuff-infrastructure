using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Bson.Serialization;
using TStuff.Domain.Entities;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Bson;
using Testcontainers.MongoDb;

namespace TStuff.Infrastructure.Data.Mongo.Tests
{
    public abstract class MongoDbIntegrationTests
    {
        public const string DatabaseName = "tstuff-tests";

        private static bool _isConventionConfigured = false;
        private static readonly object _conventionLock = new();
        private const string MongoDbImage = "mongo:8.0";

        private MongoDbContainer _mongoContainer = null!;

        public string ConnectionString => _mongoContainer.GetConnectionString();

        [OneTimeSetUp]
        public async Task OneTimeSetUp()
        {
            _mongoContainer = new MongoDbBuilder(MongoDbImage).Build();
            await _mongoContainer.StartAsync();
            ConfigureMongoDb();
        }

        [OneTimeTearDown]
        public async Task OneTimeTearDown()
        {
            await _mongoContainer.DisposeAsync();
        }

        private static void ConfigureMongoDb()
        {
            lock (_conventionLock)
            {
                if (_isConventionConfigured)
                    return;

                ConventionRegistry.Register(
                    "CustomConvention",
                    new ConventionPack { new IdMemberConvention() },
                    t => true
                );

                BsonClassMap.RegisterClassMap<Entity>(cm =>
                {
                    cm.AutoMap();
                    cm.IdMemberMap.SetSerializer(new StringSerializer(BsonType.ObjectId));
                });

                _isConventionConfigured = true;
            }
        }
    }
}