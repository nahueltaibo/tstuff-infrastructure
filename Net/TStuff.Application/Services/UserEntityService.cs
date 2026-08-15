using TStuff.Application.Abstractions.Data.Repositories;
using TStuff.Application.Abstractions.Services;
using TStuff.Domain.Entities;
using TStuff.Domain.Exceptions;

namespace TStuff.Application.Services
{
    public class UserEntityService<UE> : UserEntityReadOnlyService<UE>, IUserEntityService<UE> where UE : UserEntity
    {
        protected readonly IRepository<UE> repository;

        public UserEntityService(IRepository<UE> repository, IUserIdProvider userProvider, IAuthorizer<UE>? authorizer = null)
            : base(repository, userProvider, authorizer)
        {
            this.repository = repository;
        }

        public virtual async Task AddAsync(UE entity)
        {
            EnsureOwnerAssigned(entity);

            if (authorizer != null)
            {
                await authorizer.EnsureUserCanCreateAsync(entity);
            }

            await repository.AddAsync(entity);
        }

        public virtual async Task AddRangeAsync(IEnumerable<UE> entities)
        {
            foreach (var entity in entities)
            {
                EnsureOwnerAssigned(entity);
            }

            if (authorizer != null)
            {
                await authorizer.EnsureUserCanCreateAsync(entities);
            }

            await repository.AddRangeAsync(entities);
        }

        public virtual async Task DeleteAsync(UE entity)
        {
            if (authorizer != null)
            {
                await authorizer.EnsureUserCanDeleteAsync(entity);
            }
            await repository.DeleteAsync(entity);
        }

        public virtual async Task DeleteRangeAsync(IList<UE> entities)
        {
            if (authorizer != null)
            {
                await authorizer.EnsureUserCanDeleteAsync(entities);
            }
            await repository.DeleteRangeAsync(entities);
        }

        public virtual async Task UpdateAsync(UE entity)
        {
            EnsureOwnerAssigned(entity);

            if (authorizer != null)
            {
                await authorizer.EnsureUserCanUpdateAsync(entity);
            }
            await repository.UpdateAsync(entity);
        }

        public virtual async Task UpdateRangeAsync(IEnumerable<UE> entities)
        {
            if (authorizer != null)
            {
                await authorizer.EnsureUserCanUpdateAsync(entities);
            }
            await repository.UpdateRangeAsync(entities);
        }

        /// <summary>
        /// Assigns the current user as the owner when the caller has not supplied one.
        /// </summary>
        /// <remarks>
        /// A blank OwnerId counts as unset. Storing an entity with no owner would leave a record
        /// that the ownership filters match for a caller with no identity, so an authenticated
        /// user is required whenever the owner has to be derived rather than supplied. Callers
        /// that legitimately write on someone else's behalf — background jobs, imports — set
        /// OwnerId themselves and never reach the provider.
        /// </remarks>
        protected void EnsureOwnerAssigned(UE entity)
        {
            if (string.IsNullOrWhiteSpace(entity.OwnerId))
            {
                entity.OwnerId = userIdProvider.GetRequiredUserId();
            }
        }

        protected UE EnsureEntityExists(UE entity)
        {
            var dbEntity = repository.GetById(entity.Id);

            if (dbEntity == null)
            {
                throw new NotFoundException($"Entity with id {entity.Id} not found");
            }

            return dbEntity;
        }
    }
}
