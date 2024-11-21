using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Bson.Serialization.Serializers;
using TStuff.Data.Mongo.Configuration;
using TStuff.Data.Mongo.Repositories;
using TStuff.Data.Repositories.Abstractions;
using System;

namespace TStuff.Data.Mongo
{
    public static class ConfigurationExtensions
    {
        public static IServiceCollection AddMongoRepositories(this IServiceCollection services, Action<MongoOptions> setupAction)
        {
            var options = new MongoOptions();
            setupAction(options);

            return AddMongoRepositories(services, options);
        }

        public static IServiceCollection AddMongoRepositories(this IServiceCollection services, MongoOptions options)
        {
            if (string.IsNullOrEmpty(options.ConnectionString))
                throw new ArgumentException("MongoDB ConnectionString is required", nameof(options.ConnectionString));

            if (string.IsNullOrEmpty(options.DatabaseName))
                throw new ArgumentException("MongoDB DatabaseName is required", nameof(options.DatabaseName));

            // Register MongoDB client and database
            services.AddSingleton<IMongoClient>(sp =>
                new MongoClient(options.ConnectionString));

            services.AddSingleton<IMongoDatabase>(sp =>
                sp.GetRequiredService<IMongoClient>()
                    .GetDatabase(options.DatabaseName));

            // Register conventions
            var pack = new ConventionPack { new IdMemberConvention() };
            ConventionRegistry.Register("IdConventions", pack, t => true);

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
