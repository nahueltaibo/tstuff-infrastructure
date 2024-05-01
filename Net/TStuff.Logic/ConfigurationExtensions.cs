using Microsoft.Extensions.DependencyInjection;
using TStuff.Logic.Services;
using TStuff.Logic.Services.Abstractions;

namespace TStuff.Logic
{
    public static class ConfigurationExtensions
    {
        // Injects to DI all required dependencies
        public static IServiceCollection AddTStuffServices(this IServiceCollection services)
        {
            services.AddScoped(typeof(IReadOnlyService<>), typeof(ReadOnlyService<>));
            services.AddScoped(typeof(IService<>), typeof(Service<>));
            services.AddScoped(typeof(IUserSpecificReadOnlyService<>), typeof(UserSpecificReadOnlyService<>));
            services.AddScoped(typeof(IUserSpecificService<>), typeof(UserSpecificService<>));

            services.AddScoped<IEmailService, EmailService>();

            return services;
        }
    }
}
