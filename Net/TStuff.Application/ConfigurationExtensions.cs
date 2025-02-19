using Microsoft.Extensions.DependencyInjection;
using TStuff.Application.Abstractions.Services;
using TStuff.Application.Services;

namespace TStuff.Application
{
    public static class ConfigurationExtensions
    {
        // Injects to DI all required dependencies
        public static IServiceCollection AddTStuffServices(this IServiceCollection services)
        {
            services.AddScoped(typeof(IReadOnlyService<>), typeof(ReadOnlyService<>));
            services.AddScoped(typeof(IService<>), typeof(Service<>));
            services.AddScoped(typeof(IUserEntityReadOnlyService<>), typeof(UserEntityReadOnlyService<>));
            services.AddScoped(typeof(IUserEntityService<>), typeof(UserEntityService<>));

            return services;
        }
    }
}
