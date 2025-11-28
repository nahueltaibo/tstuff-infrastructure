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
            if (entity.OwnerId == null)
            {
                entity.OwnerId = userIdProvider.GetUserId();
            }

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
                if (entity.OwnerId == null)
                {
                    entity.OwnerId = userIdProvider.GetUserId();
                }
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
            if (entity.OwnerId == null)
            {
                entity.OwnerId = userIdProvider.GetUserId();
            }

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
