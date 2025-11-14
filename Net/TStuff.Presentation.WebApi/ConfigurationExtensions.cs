using Microsoft.Extensions.DependencyInjection;

namespace TStuff.WebApi
{
    public static class ConfigurationExtensions
    {
        // Injects to DI all required dependencies
        public static IServiceCollection AddTStuffControllers(this IServiceCollection services)
        {
            return services;
        }
    }
}
