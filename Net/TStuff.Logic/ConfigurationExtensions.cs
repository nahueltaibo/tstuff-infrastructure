using Microsoft.Extensions.DependencyInjection;
using TStuff.Logic.Abstractions.Operations;
using TStuff.Model.Data;

namespace TStuff.Logic
{
    public static class ConfigurationExtensions
    {
        public static IServiceCollection AddTStuffEntityValidator<TEntity, TValidator>(this IServiceCollection services)
            where TEntity : Entity
            where TValidator : class, IValidateOperation<TEntity>
        {
            services.AddScoped<IValidateOperation<TEntity>, TValidator>();
            return services;
        }
    }
}
