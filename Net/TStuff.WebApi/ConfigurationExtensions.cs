using Microsoft.Extensions.DependencyInjection;
using TStuff.WebApi.Abstractions;
using TStuff.WebApi.Controllers;
using TStuff.Logic;

namespace TStuff.WebApi
{
    public static class ConfigurationExtensions
    {
        // Injects to DI all required dependencies
        public static IServiceCollection AddTStuffWebApi(this IServiceCollection services)
        {
            services.AddScoped(typeof(IReadOnlyController<>), typeof(ReadOnlyController<>));
            services.AddScoped(typeof(IUserSpecificReadOnlyController<>), typeof(UserSpecificReadOnlyController<>));
            services.AddScoped(typeof(ICrudController<>), typeof(CrudController<>));
            services.AddScoped(typeof(IUserSpecificCrudController<>), typeof(UserSpecificCrudController<>));
            services.AddScoped(typeof(IEnumController<>), typeof(EnumController<>));

            return services;
        }
    }
}
