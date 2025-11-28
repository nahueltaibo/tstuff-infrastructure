using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Bson.Serialization;
using TStuff.Domain.Entities;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Bson;

namespace TStuff.Infrastructure.Data.Mongo.Tests
{
    public class MongoDbIntegrationTests
    {
        public const string ConnectionString = "mongodb+srv://tstuff-tester:OxjcRYeOKLmDpCjC@tstuff-tests.hjmeobj.mongodb.net/";
        public const string DatabaseName = "tstuff-tests";

        private static bool _isConfigured = false;

        public MongoDbIntegrationTests()
        {
            ConfigureMongoDb();
        }

        private void ConfigureMongoDb()
        {
            if (_isConfigured)
            {
                return;
            }

            ConventionRegistry.Register(
                "CustomConvention",
                new ConventionPack
                {
                    new IdMemberConvention()
                },
                t => true // Apply conventions to all types
            );

            // Configure how the ID of the entit is serialized
            BsonClassMap.RegisterClassMap<Entity>(cm =>
            {
                cm.AutoMap();
                cm.IdMemberMap.SetSerializer(new StringSerializer(BsonType.ObjectId));
            });


            _isConfigured = true;
        }
    }
}