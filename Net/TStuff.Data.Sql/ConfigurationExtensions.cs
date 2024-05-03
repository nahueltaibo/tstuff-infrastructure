using Microsoft.Extensions.DependencyInjection;
using TStuff.Data.Repositories.Abstractions;
using TStuff.Data.Sql.Repositories;

namespace TStuff.Data.Sql
{
    public static class ConfigurationExtensions
    {
        // Injects to DI all required dependencies
        public static IServiceCollection AddTStuffSqlRepositories(this IServiceCollection services)
        {
            services.AddScoped(typeof(IReadOnlyRepository<>), typeof(ReadOnlySqlRepository<>));
            services.AddScoped(typeof(IRepository<>), typeof(SqlRepository<>));

            return services;
        }
    }
}
