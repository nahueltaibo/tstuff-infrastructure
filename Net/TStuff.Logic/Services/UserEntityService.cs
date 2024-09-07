using TStuff.Data.Repositories.Abstractions;
using TStuff.Logic.Services.Abstractions;
using TStuff.Model.Data;
using TStuff.Model.Exceptions;

namespace TStuff.Logic.Services
{
    public class UserEntityService<UE> : UserEntityReadOnlyService<UE>, IUserEntityService<UE> where UE : UserEntity
    {
        private readonly IRepository<UE> repository;

        public UserEntityService(IRepository<UE> repository, IUserIdProvider userIdProvider) : base(repository, userIdProvider)
        {
            this.repository = repository;
        }

        public virtual void Add(UE entity)
        {
            var userId = userIdProvider.GetUserId();
            if (userId == null)
            {
                throw new NotAuthorizedException("User not authorized to add entity");
            }
            entity.UserId = userId;
            this.repository.Add(entity);
        }

        public virtual async Task AddAsync(UE entity)
        {
            var userId = userIdProvider.GetUserId();
            if (userId == null)
            {
                throw new NotAuthorizedException("User not authorized to add entity");
            }
            entity.UserId = userId;
            await repository.AddAsync(entity);
        }

        public virtual void AddRange(IEnumerable<UE> entities)
        {
            foreach (var entity in entities)
            {
                var userId = userIdProvider.GetUserId();
                if (userId == null)
                {
                    throw new NotAuthorizedException("User not authorized to add entity");
                }
                entity.UserId = userId;
            }
            repository.AddRange(entities);
        }

        public virtual async Task AddRangeAsync(IEnumerable<UE> entities)
        {
            foreach (var entity in entities)
            {
                var userId = userIdProvider.GetUserId();
                if (userId == null)
                {
                    throw new NotAuthorizedException("User not authorized to add entity");
                }
                entity.UserId = userId;
            }
            await repository.AddRangeAsync(entities);
        }

        public virtual void Delete(UE entity)
        {
            if (userIdProvider.GetUserId() != entity.UserId)
            {
                throw new NotAuthorizedException($"User not authorized to delete entity with id {entity.Id}");
            }
            repository.Delete(entity);
        }

        public virtual async Task DeleteAsync(UE entity)
        {
            if (userIdProvider.GetUserId() != entity.UserId)
            {
                throw new NotAuthorizedException($"User not authorized to delete entity with id {entity.Id}");
            }
            await repository.DeleteAsync(entity);
        }

        public virtual async Task DeleteRangeAsync(IList<UE> entities)
        {
            foreach (var entity in entities)
            {
                if (userIdProvider.GetUserId() != entity.UserId)
                {
                    throw new NotAuthorizedException($"User not authorized to delete entity with id {entity.Id}");
                }
            }
            await repository.DeleteRangeAsync(entities);
        }

        public virtual void Update(UE entity)
        {
            if (userIdProvider.GetUserId() != entity.UserId)
            {
                throw new NotAuthorizedException($"User not authorized to delete entity with id {entity.Id}");
            }

            repository.Update(entity);
        }

        public virtual async Task UpdateAsync(UE entity)
        {
            if (userIdProvider.GetUserId() != entity.UserId)
            {
                throw new NotAuthorizedException($"User not authorized to delete entity with id {entity.Id}");
            }
            await repository.UpdateAsync(entity);
        }

        public virtual void UpdateRange(IEnumerable<UE> entities)
        {
            foreach (var entity in entities)
            {
                if (userIdProvider.GetUserId() != entity.UserId)
                {
                    throw new NotAuthorizedException($"User not authorized to delete entity with id {entity.Id}");
                }
            }
            repository.UpdateRange(entities);
        }

        public virtual async Task UpdateRangeAsync(IEnumerable<UE> entities)
        {
            foreach (var entity in entities)
            {
                if (userIdProvider.GetUserId() != entity.UserId)
                {
                    throw new NotAuthorizedException($"User not authorized to delete entity with id {entity.Id}");
                }
            }
            await repository.UpdateRangeAsync(entities);
        }
    }
}
