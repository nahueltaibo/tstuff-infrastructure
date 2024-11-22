using Microsoft.Extensions.DependencyInjection;
using TStuff.Logic.Abstractions;
using TStuff.Logic.Abstractions.Operations;
using TStuff.Logic.EntityOperations;
using TStuff.Logic.Services.Authorization;
using TStuff.Model.Data;

namespace TStuff.Logic
{
    public static class ConfigurationExtensions
    {
        //public static IServiceCollection AddTStuffLogic(this IServiceCollection services)
        //{
        //    // Register base services
        //    services.AddScoped(typeof(IReadOperation<>), typeof(ReadOperation<>));
        //    services.AddScoped(typeof(ICreateOperation<>), typeof(CreateOperation<>));
        //    services.AddScoped(typeof(IUpdateOperation<>), typeof(UpdateOperation<>));
        //    services.AddScoped(typeof(IDeleteOperation<>), typeof(DeleteOperation<>));
        //    services.AddScoped(typeof(IQueryOperation<>), typeof(QueryOperation<>));

        //    return services;
        //}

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
                services.Decorate(typeof(IReadOperation<>).MakeGenericType(type), entityType);
                services.Decorate(typeof(ICreateOperation<>).MakeGenericType(type), entityType);
                services.Decorate(typeof(IUpdateOperation<>).MakeGenericType(type), entityType);
                services.Decorate(typeof(IDeleteOperation<>).MakeGenericType(type), entityType);
            }

            return services;
        }

        //public static IServiceCollection AddTStuffLogicWithAuthorization(this IServiceCollection services)
        //{
        //    return services
        //        .AddTStuffLogic()
        //        .AddTStuffAuthorization();
        //}

        public static IServiceCollection AddTStuffEntityValidator<TEntity, TValidator>(this IServiceCollection services)
            where TEntity : Entity
            where TValidator : class, IValidateOperation<TEntity>
        {
            services.AddScoped<IValidateOperation<TEntity>, TValidator>();
            return services;
        }
    }
}
