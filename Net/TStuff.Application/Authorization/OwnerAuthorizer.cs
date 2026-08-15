using TStuff.Application.Abstractions.Services;
using TStuff.Domain.Entities;
using TStuff.Domain.Exceptions;

namespace TStuff.Application.Abstractions.Authorization
{
    public class OwnerAuthorizer<UE> : IAuthorizer<UE> where UE : UserEntity
    {
        private readonly IUserIdProvider userIdProvider;

        public OwnerAuthorizer(IUserIdProvider userIdProvider)
        {
            this.userIdProvider = userIdProvider;
        }

        public async Task<IQueryable<UE>> ApplyAuthorizationFilter(IQueryable<UE> query)
        {
            var userId = userIdProvider.GetRequiredUserId();
            return await Task.FromResult(query.Where(ue => ue.OwnerId == userId));
        }

        public async Task EnsureUserCanReadAsync(UE entity)
        {
            await EnsureUserOwnsEntityAsync(entity);
        }

        public async Task EnsureUserCanReadAsync(IEnumerable<UE> entities)
        {
            await EnsureUserOwnsEntitiesAsync(entities);
        }

        public async Task EnsureUserCanCreateAsync(UE entity)
        {
            await EnsureUserOwnsEntityAsync(entity);
        }

        public async Task EnsureUserCanCreateAsync(IEnumerable<UE> entities)
        {
            await EnsureUserOwnsEntitiesAsync(entities);
        }

        public async Task EnsureUserCanUpdateAsync(UE entity)
        {
            await EnsureUserOwnsEntityAsync(entity);
        }

        public async Task EnsureUserCanUpdateAsync(IEnumerable<UE> entities)
        {
            await EnsureUserOwnsEntitiesAsync(entities);
        }

        public async Task EnsureUserCanDeleteAsync(UE entity)
        {
            await EnsureUserOwnsEntityAsync(entity);
        }

        public async Task EnsureUserCanDeleteAsync(IEnumerable<UE> entities)
        {
            await EnsureUserOwnsEntitiesAsync(entities);
        }

        private async Task EnsureUserOwnsEntitiesAsync(IEnumerable<UE> entities)
        {
            var userId = userIdProvider.GetRequiredUserId();
            foreach (var entity in entities)
            {
                await EnsureUserOwnsEntityAsync(entity, userId);
            }
        }

        private async Task EnsureUserOwnsEntityAsync(UE entity, string? userId = null)
        {
            userId = userId ?? userIdProvider.GetRequiredUserId();
            if (entity != null && entity.OwnerId != userId)
            {
                throw new NotAuthorizedException($"User {userId} cant access {typeof(UE).Name} {entity.Id}");
            }

            await Task.CompletedTask;
        }
    }
}
