using Microsoft.Extensions.DependencyInjection;
using Scrutor;
using TStuff.Logic.Services.Abstractions;
using TStuff.Logic.Services.Authorization;
using TStuff.Logic.Services.EntityOperations;
using TStuff.Model.Data;

namespace TStuff.Logic
{
    public static class ConfigurationExtensions
    {
        public static IServiceCollection AddTStuffLogic(this IServiceCollection services)
        {
            // Register base services
            services.AddScoped(typeof(IEntityReader<>), typeof(EntityReaderService<>));
            services.AddScoped(typeof(IEntityCreator<>), typeof(EntityCreatorService<>));
            services.AddScoped(typeof(IEntityUpdater<>), typeof(EntityUpdaterService<>));
            services.AddScoped(typeof(IEntityDeleter<>), typeof(EntityDeleterService<>));

            return services;
        }

        public static IServiceCollection AddTStuffAuthorization(this IServiceCollection services)
        {
            services.Decorate(typeof(IEntityReader<>), typeof(AuthorizationDecorator<>));
            services.Decorate(typeof(IEntityCreator<>), typeof(AuthorizationDecorator<>));
            services.Decorate(typeof(IEntityUpdater<>), typeof(AuthorizationDecorator<>));
            services.Decorate(typeof(IEntityDeleter<>), typeof(AuthorizationDecorator<>));

            return services;
        }

        public static IServiceCollection AddTStuffLogicWithAuthorization(this IServiceCollection services)
        {
            return services
                .AddTStuffLogic()
                .AddTStuffAuthorization();
        }

        public static IServiceCollection AddTStuffEntityValidator<TEntity, TValidator>(this IServiceCollection services)
            where TEntity : Entity
            where TValidator : class, IEntityValidator<TEntity>
        {
            services.AddScoped<IEntityValidator<TEntity>, TValidator>();
            return services;
        }

        public static IServiceCollection AddTStuffQueryStrategy<TEntity, TStrategy>(this IServiceCollection services)
            where TEntity : Entity
            where TStrategy : class, IQueryStrategy<TEntity>
        {
            services.AddScoped<IQueryStrategy<TEntity>, TStrategy>();
            return services;
        }
    }
}
