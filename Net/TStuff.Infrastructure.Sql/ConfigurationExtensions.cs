using Microsoft.Extensions.DependencyInjection;
using TStuff.Application.Abstractions.Repositories;
using TStuff.Persistance.Sql.Repositories;

namespace TStuff.Persistance.Sql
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
