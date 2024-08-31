using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Bson.Serialization.Serializers;
using TStuff.Data.Mongo.Repositories;
using TStuff.Data.Repositories.Abstractions;
using TStuff.Model.Data;

namespace TStuff.Data.Mongo
{
    public static class ConfigurationExtensions
    {
        private static object _lock = new object();

        // Injects to DI all required dependencies
        public static IServiceCollection AddTStuffMongoRepositories(this IServiceCollection services)
        {
            ConventionRegistry.Register(
                "CustomConvention",
                new ConventionPack
                {
                    new IdMemberConvention()
                },
                t => true // Apply conventions to all types
            );

            // Configure how the ID of the entit is serialized
            lock (_lock)
            {
                if (!BsonClassMap.IsClassMapRegistered(typeof(Entity)))
                {
                    BsonClassMap.RegisterClassMap<Entity>(cm =>
                    {
                        cm.AutoMap();
                        cm.IdMemberMap.SetSerializer(new StringSerializer(BsonType.ObjectId));
                    });
                }

            }

            services.AddScoped(typeof(IReadOnlyRepository<>), typeof(ReadOnlyMongoRepository<>));
            services.AddScoped(typeof(IRepository<>), typeof(MongoRepository<>));

            return services;
        }
    }

    public class IdMemberConvention : IMemberMapConvention
    {
        public string Name => "IdMemberConvention";

        public void Apply(BsonMemberMap memberMap)
        {
            if (memberMap.MemberName == "Id" && memberMap.MemberType == typeof(string))
            {
                memberMap.SetElementName("_id");
                memberMap.SetSerializer(new StringSerializer(BsonType.ObjectId));
            }
        }
    }
}
