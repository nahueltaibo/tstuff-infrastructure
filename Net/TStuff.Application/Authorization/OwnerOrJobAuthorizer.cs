using TStuff.Application.Abstractions.Services;
using TStuff.Domain.Entities;
using TStuff.Domain.Exceptions;

namespace TStuff.Application.Abstractions.Authorization
{
    public class OwnerOrJobAuthorizer<UE> : IAuthorizer<UE> where UE : UserEntity
    {
        private readonly IUserIdProvider userIdProvider;
        private readonly IJobAuthenticationService jobAuthenticationService;

        public OwnerOrJobAuthorizer(IUserIdProvider userIdProvider, IJobAuthenticationService jobAuthenticationService)
        {
            this.userIdProvider = userIdProvider;
            this.jobAuthenticationService = jobAuthenticationService;
        }

        public async Task<IQueryable<UE>> ApplyAuthorizationFilter(IQueryable<UE> query)
        {
            var userId = userIdProvider.GetUserId();

            if (userId == jobAuthenticationService.GetJobUserId())
            {
                return query; // Job users can see all entities
            }

            return query.Where(ue => ue.OwnerId == userId);
        }

        public Task EnsureUserCanReadAsync(UE entity) => EnsureUserHasAccess(entity);
        public Task EnsureUserCanReadAsync(IEnumerable<UE> entities) => EnsureUserHasAccessToAll(entities);
        public Task EnsureUserCanCreateAsync(UE entity) => EnsureUserHasAccess(entity);
        public Task EnsureUserCanCreateAsync(IEnumerable<UE> entities) => EnsureUserHasAccessToAll(entities);
        public Task EnsureUserCanUpdateAsync(UE entity) => EnsureUserHasAccess(entity);
        public Task EnsureUserCanUpdateAsync(IEnumerable<UE> entities) => EnsureUserHasAccessToAll(entities);
        public Task EnsureUserCanDeleteAsync(UE entity) => EnsureUserHasAccess(entity);
        public Task EnsureUserCanDeleteAsync(IEnumerable<UE> entities) => EnsureUserHasAccessToAll(entities);

        private async Task EnsureUserHasAccess(UE entity, string? userId = null)
        {
            if (entity == null) return;

            userId = userId ?? userIdProvider.GetUserId();

            if (userId == jobAuthenticationService.GetJobUserId())
            {
                return;
            }

            if (entity.OwnerId != userId)
            {
                throw new NotAuthorizedException($"User {userId} cannot access {typeof(UE).Name} {entity.Id}");
            }
        }

        private async Task EnsureUserHasAccessToAll(IEnumerable<UE> entities)
        {
            var userId = userIdProvider.GetUserId();
            foreach (var entity in entities)
            {
                await EnsureUserHasAccess(entity, userId);
            }
        }
    }
}
