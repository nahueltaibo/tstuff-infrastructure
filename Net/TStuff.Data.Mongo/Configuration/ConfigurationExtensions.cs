using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Bson.Serialization.Serializers;
using TStuff.Data.Mongo.Configuration;
using TStuff.Data.Mongo.Repositories;
using TStuff.Data.Repositories.Abstractions;
using Microsoft.Extensions.Logging;
using TStuff.Data.Mongo.Migrations;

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
            services.AddScoped(typeof(IQueryRepository<>), typeof(MongoQueryRepository<>));
            services.AddScoped(typeof(IReadRepository<>), typeof(MongoGetRepository<>));
            services.AddScoped(typeof(ICreateRepository<>), typeof(MongoCreateRepository<>));
            services.AddScoped(typeof(IUpdateRepository<>), typeof(MongoUpdateRepository<>));
            services.AddScoped(typeof(IDeleteRepository<>), typeof(MongoDeleteRepository<>));

            return services;
        }

        public static IServiceCollection AddMongoDbMigrations(
            this IServiceCollection services,
            string connectionString,
            string databaseName)
        {
            services.AddScoped<MigrationRunner>(sp =>
            {
                var client = new MongoClient(connectionString);
                var database = client.GetDatabase(databaseName);
                var logger = sp.GetRequiredService<ILogger<MigrationRunner>>();
                var migrations = sp.GetServices<IMigration>();

                return new MigrationRunner(database, logger, migrations);
            });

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
