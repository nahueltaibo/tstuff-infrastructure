using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Bson.Serialization.Serializers;
using TStuff.Data.Mongo.Repositories;
using TStuff.Data.Repositories.Abstractions;

namespace TStuff.Data.Mongo
{
    public static class ConfigurationExtensions
    {
        public static IServiceCollection AddMongoRepositories(this IServiceCollection services)
        {
            // Register individual operation implementations
            services.AddScoped(typeof(IEntityQuery<>), typeof(MongoEntityQuery<>));
            services.AddScoped(typeof(IEntityFinder<>), typeof(MongoEntityFinder<>));
            services.AddScoped(typeof(IEntityInserter<>), typeof(MongoEntityInserter<>));
            services.AddScoped(typeof(IEntityModifier<>), typeof(MongoEntityModifier<>));
            services.AddScoped(typeof(IEntityRemover<>), typeof(MongoEntityRemover<>));

            // Add repositories from base package
            services.AddRepositories();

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
