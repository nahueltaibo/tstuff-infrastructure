using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Bson.Serialization.Serializers;
using TStuff.Infrastructure.Data.Mongo.Repositories;
using TStuff.Application.Abstractions.Data.Repositories;
using TStuff.Domain.Entities;
using MongoDB.Driver;
using TStuff.Infrastructure.Data.Mongo.Migrations;
using Microsoft.Extensions.Hosting;

namespace TStuff.Infrastructure.Data.Mongo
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

            // Register all migration types
            RegisterMigrations(services);

            // Validate migration versions using the service provider
            services.AddSingleton<IMigrationVersionValidator, MigrationVersionValidator>();

            return services;
        }

        private static void RegisterMigrations(IServiceCollection services)
        {
            var migrationType = typeof(IMigration);
            var migrationTypes = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => a.GetTypes())
                .Where(t => migrationType.IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract);

            foreach (var type in migrationTypes)
            {
                services.AddTransient(migrationType, type);
            }
        }

        // Create a new interface for migration validation
        public interface IMigrationVersionValidator
        {
            void ValidateMigrationVersions(IServiceProvider serviceProvider);
        }

        // Create a new class for migration validation
        public class MigrationVersionValidator : IMigrationVersionValidator
        {
            public void ValidateMigrationVersions(IServiceProvider serviceProvider)
            {
                var migrations = serviceProvider.GetServices<IMigration>().ToList();

                var versions = migrations
                    .Select(m => new { Type = m.GetType(), Version = m.Version })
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

        // Update the RunMongoMigrationsAsync method
        public static async Task RunMongoMigrationsAsync(this IHost host)
        {
            using var scope = host.Services.CreateScope();
            var validator = scope.ServiceProvider.GetRequiredService<IMigrationVersionValidator>();
            validator.ValidateMigrationVersions(scope.ServiceProvider);
            
            var migrationRunner = scope.ServiceProvider.GetRequiredService<MongoMigrationRunner>();
            await migrationRunner.RunMigrationsAsync();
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
