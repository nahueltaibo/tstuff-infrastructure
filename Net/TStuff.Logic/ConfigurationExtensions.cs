using Microsoft.Extensions.DependencyInjection;
using TStuff.Logic.EntityOperations;
using TStuff.Logic.Services.Abstractions;
using TStuff.Logic.Services.Authorization;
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
            services.AddScoped(typeof(IEntityQuerier<>), typeof(EntityQuerierService<>));

            return services;
        }

        public static IServiceCollection AddTStuffAuthorization(
            this IServiceCollection services,
            params Type[] typesToAuthorize)
        {
            // Register default authorizer for all entity types
            services.AddScoped(typeof(IEntityAuthorizer<>), typeof(DefaultEntityAuthorizer<>));

            foreach (var type in typesToAuthorize)
            {
                // Decorate only specified types
                var entityType = typeof(AuthorizationDecorator<>).MakeGenericType(type);
                services.Decorate(typeof(IEntityReader<>).MakeGenericType(type), entityType);
                services.Decorate(typeof(IEntityCreator<>).MakeGenericType(type), entityType);
                services.Decorate(typeof(IEntityUpdater<>).MakeGenericType(type), entityType);
                services.Decorate(typeof(IEntityDeleter<>).MakeGenericType(type), entityType);
            }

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
    }
}
