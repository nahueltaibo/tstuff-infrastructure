using TStuff.Data.Repositories.Abstractions;
using TStuff.Logic.Services.Abstractions;
using TStuff.Model.Data;
using TStuff.Model.Exceptions;

namespace TStuff.Logic.Services
{
    public class UserEntityService<UE> : UserEntityReadOnlyService<UE>, IUserEntityService<UE> where UE : UserEntity
    {
        protected readonly IRepository<UE> repository;

        public UserEntityService(IRepository<UE> repository, IUserIdProvider userIdProvider) : base(repository, userIdProvider)
        {
            this.repository = repository;
        }

        public virtual void Add(UE entity)
        {
            SetLoggedInUser(entity);
            this.repository.Add(entity);
        }

        public virtual async Task AddAsync(UE entity)
        {
            SetLoggedInUser(entity);
            await repository.AddAsync(entity);
        }

        public virtual void AddRange(IEnumerable<UE> entities)
        {
            SetLoggedInUser(entities);
            repository.AddRange(entities);
        }

        public virtual async Task AddRangeAsync(IEnumerable<UE> entities)
        {
            SetLoggedInUser(entities);
            await repository.AddRangeAsync(entities);
        }

        public virtual void Delete(UE entity)
        {
            ValidateUserHasAccess(entity);
            repository.Delete(entity);
        }

        public virtual async Task DeleteAsync(UE entity)
        {
            await ValidateUserHasAccessAsync(entity);
            await repository.DeleteAsync(entity);
        }

        public virtual async Task DeleteRangeAsync(IList<UE> entities)
        {
            await ValidateUserHasAccessAsync(entities);
            await repository.DeleteRangeAsync(entities);
        }

        public virtual void Update(UE entity)
        {
            ValidateUserHasAccess(entity);
            repository.Update(entity);
        }

        public virtual async Task UpdateAsync(UE entity)
        {
            await ValidateUserHasAccessAsync(entity);
            await repository.UpdateAsync(entity);
        }

        public virtual void UpdateRange(IEnumerable<UE> entities)
        {
            ValidateUserHasAccess(entities);
            repository.UpdateRange(entities);
        }

        public virtual async Task UpdateRangeAsync(IEnumerable<UE> entities)
        {
            await ValidateUserHasAccessAsync(entities);
            await repository.UpdateRangeAsync(entities);
        }

        protected void SetLoggedInUser(UE entity)
        {
            string userId = EnsureUserLoggedIn();
            entity.OwnerId = userId;
        }

        protected void SetLoggedInUser(IEnumerable<UE> entities)
        {
            var userId = EnsureUserLoggedIn();

            foreach (var entity in entities)
            {
                entity.OwnerId = userId;
            }
        }

        protected string EnsureUserLoggedIn()
        {
            var userId = userIdProvider.GetUserId();
            if (userId == null)
            {
                throw new NotAuthorizedException("User not authorized to add entity");
            }

            return userId;
        }

        protected void ValidateUserHasAccess(UE entity)
        {
            var dbEntity = EnsureEntityExists(entity);
            EnsureEntityBelongsToUser(entity, dbEntity);
        }

        protected async Task ValidateUserHasAccessAsync(UE entity)
        {
            var dbEntity = await repository.GetByIdAsync(entity.Id);
            if (dbEntity == null)
            {
                throw new NotFoundException($"Entity with id {entity.Id} not found");
            }
            if (userIdProvider.GetUserId() != dbEntity.OwnerId)
            {
                throw new NotAuthorizedException($"User not authorized to update entity with id {entity.Id}");
            }

            entity.OwnerId = dbEntity.OwnerId;
            entity.CreatedOn = dbEntity.CreatedOn;
            entity.UpdatedOn = DateTime.UtcNow;
        }

        protected void ValidateUserHasAccess(IEnumerable<UE> entities)
        {
            var dbEntities = repository.GetByIds(entities.Select(e => e.Id).ToArray());
            foreach (var entity in entities)
            {
                var dbEntity = dbEntities.FirstOrDefault(dbe => dbe.Id == entity.Id);
                if (dbEntity == null)
                {
                    throw new NotFoundException($"Entity with id {entity.Id} not found");
                }

                if (userIdProvider.GetUserId() != dbEntity.OwnerId)
                {
                    throw new NotAuthorizedException($"User not authorized to update entity with id {entity.Id}");
                }

                entity.OwnerId = dbEntity.OwnerId;
                entity.CreatedOn = dbEntity.CreatedOn;
                entity.UpdatedOn = DateTime.UtcNow;
            }
        }

        protected async Task ValidateUserHasAccessAsync(IEnumerable<UE> entities)
        {
            var dbEntities = await repository.GetByIdsAsync(entities.Select(e => e.Id).ToArray());
            foreach (var entity in entities)
            {
                var dbEntity = dbEntities.FirstOrDefault(dbe => dbe.Id == entity.Id);
                if (dbEntity == null)
                {
                    throw new NotFoundException($"Entity with id {entity.Id} not found");
                }

                if (userIdProvider.GetUserId() != dbEntity.OwnerId)
                {
                    throw new NotAuthorizedException($"User not authorized to update entity with id {entity.Id}");
                }

                entity.OwnerId = dbEntity.OwnerId;
                entity.CreatedOn = dbEntity.CreatedOn;
                entity.UpdatedOn = DateTime.UtcNow;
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

        protected void EnsureEntityBelongsToUser(UE entity, UE dbEntity)
        {
            if (userIdProvider.GetUserId() != dbEntity.OwnerId)
            {
                throw new NotAuthorizedException($"User not authorized to update entity with id {entity.Id}");
            }

            entity.OwnerId = dbEntity.OwnerId;
            entity.CreatedOn = dbEntity.CreatedOn;
            entity.UpdatedOn = DateTime.UtcNow;
        }
    }
}
