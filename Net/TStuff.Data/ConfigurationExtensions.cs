using Microsoft.Extensions.DependencyInjection;
using TStuff.Data.Repositories;
using TStuff.Data.Repositories.Abstractions;

namespace TStuff.Data
{
    public static class ConfigurationExtensions
    {
        public static IServiceCollection AddRepositories(this IServiceCollection services)
        {
            services.AddScoped(typeof(IReadOnlyRepository<>), typeof(ReadOnlyRepository<>));
            services.AddScoped(typeof(IRepository<>), typeof(Repository<>));

            return services;
        }
    }
}