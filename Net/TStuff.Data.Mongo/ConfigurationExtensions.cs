using Microsoft.Extensions.DependencyInjection;
using TStuff.Data.Mongo.Repositories;
using TStuff.Data.Repositories.Abstractions;

namespace TStuff.Data.Sql
{
    public static class ConfigurationExtensions
    {
        // Injects to DI all required dependencies
        public static IServiceCollection AddTStuffSqlRepositories(this IServiceCollection services)
        {
            services.AddScoped(typeof(IReadOnlyRepository<>), typeof(ReadOnlyMongoRepository<>));
            services.AddScoped(typeof(IRepository<>), typeof(MongoRepository<>));

            return services;
        }
    }
}
