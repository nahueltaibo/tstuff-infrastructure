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
            var userId = userIdProvider.GetRequiredUserId();

            if (IsJobUser(userId))
            {
                return await Task.FromResult(query); // Job users can see all entities
            }

            return await Task.FromResult(query.Where(ue => ue.OwnerId == userId));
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

            userId = userId ?? userIdProvider.GetRequiredUserId();

            if (IsJobUser(userId))
            {
                return;
            }

            if (entity.OwnerId != userId)
            {
                throw new NotAuthorizedException($"User {userId} cannot access {typeof(UE).Name} {entity.Id}");
            }

            await Task.CompletedTask;
        }

        private async Task EnsureUserHasAccessToAll(IEnumerable<UE> entities)
        {
            var userId = userIdProvider.GetRequiredUserId();
            foreach (var entity in entities)
            {
                await EnsureUserHasAccess(entity, userId);
            }
        }

        /// <summary>
        /// True when the caller is the configured background-job identity.
        /// </summary>
        /// <remarks>
        /// The blank check is load-bearing. <see cref="Domain.Configuration.JobAuthenticationOptions.SystemUserId"/>
        /// defaults to an empty string, so an application that never configured job authentication
        /// has a blank job id. Comparing that directly against a blank user id matches, and the
        /// caller would be granted unrestricted access to every entity.
        /// </remarks>
        private bool IsJobUser(string userId)
        {
            var jobUserId = jobAuthenticationService.GetJobUserId();

            return !string.IsNullOrWhiteSpace(jobUserId)
                && string.Equals(jobUserId, userId, StringComparison.Ordinal);
        }
    }
}
