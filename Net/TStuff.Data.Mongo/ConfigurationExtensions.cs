using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Bson.Serialization.Serializers;
using TStuff.Data.Mongo.Repositories;
using TStuff.Data.Repositories.Abstractions;
using TStuff.Model.Data;
using MongoDB.Driver;
using TStuff.Data.Mongo.Migrations;
using Microsoft.Extensions.Hosting;

namespace TStuff.Data.Mongo
{
    public static class ConfigurationExtensions
    {
        private static object _lock = new object();

        // Injects to DI all required dependencies
        public static IServiceCollection AddTStuffMongoRepositories(this IServiceCollection services, Action<MongoOptions> configureOptions = null)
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

            // Add migration services
            services.AddScoped<MongoMigrationRunner>();

            // Validate migration versions
            ValidateMigrationVersions();

            return services;
        }

        // Helper method to run migrations
        public static async Task RunMongoMigrationsAsync(this IHost host)
        {
            using var scope = host.Services.CreateScope();
            var migrationRunner = scope.ServiceProvider.GetRequiredService<MongoMigrationRunner>();
            await migrationRunner.RunMigrationsAsync();
        }

        // Add this new private method
        private static void ValidateMigrationVersions()
        {
            var migrationType = typeof(IMigration);
            var migrationTypes = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => a.GetTypes())
                .Where(t => migrationType.IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract)
                .ToList();

            var versions = migrationTypes
                .Select(t =>
                {
                    var migration = Activator.CreateInstance(t) as IMigration;
                    return new { Type = t, Version = migration?.Version ?? 0 };
                })
                .ToList();

            var duplicates = versions
                .GroupBy(v => v.Version)
                .Where(g => g.Count() > 1)
                .ToList();

            if (duplicates.Any())
            {
                var duplicateVersions = duplicates
                    .Select(g => $"Version {g.Key} is used by: {string.Join(", ", g.Select(v => v.Type.Name))}")
                    .ToList();

                throw new InvalidOperationException(
                    $"Duplicate migration versions found:\n{string.Join("\n", duplicateVersions)}");
            }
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

    public class MongoOptions
    {
        public string ConnectionString { get; set; }
        public string DatabaseName { get; set; }
    }
}
