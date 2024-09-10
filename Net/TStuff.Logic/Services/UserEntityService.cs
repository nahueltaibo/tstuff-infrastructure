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
            var userId = userIdProvider.GetUserId();
            if (userId == null)
            {
                throw new NotAuthorizedException("User not authorized to add entity");
            }

            foreach (var entity in entities)
            {
                entity.UserId = userId;
            }
            repository.AddRange(entities);
        }

        public virtual async Task AddRangeAsync(IEnumerable<UE> entities)
        {
            var userId = userIdProvider.GetUserId();
            if (userId == null)
            {
                throw new NotAuthorizedException("User not authorized to add entity");
            }

            foreach (var entity in entities)
            {
                entity.UserId = userId;
            }
            await repository.AddRangeAsync(entities);
        }

        public virtual void Delete(UE entity)
        {
            ValidateThatHasAccess(entity);

            repository.Delete(entity);
        }

        public virtual async Task DeleteAsync(UE entity)
        {
            await ValidateThatHasAccessAsync(entity);
            await repository.DeleteAsync(entity);
        }

        public virtual async Task DeleteRangeAsync(IList<UE> entities)
        {
            await ValidateThatHasAccessAsync(entities);
            await repository.DeleteRangeAsync(entities);
        }

        public virtual void Update(UE entity)
        {
            ValidateThatHasAccess(entity);
            repository.Update(entity);
        }

        public virtual async Task UpdateAsync(UE entity)
        {
            await ValidateThatHasAccessAsync(entity);
            await repository.UpdateAsync(entity);
        }

        public virtual void UpdateRange(IEnumerable<UE> entities)
        {
            ValidateThatHasAccess(entities);
            repository.UpdateRange(entities);
        }

        public virtual async Task UpdateRangeAsync(IEnumerable<UE> entities)
        {
            var dbEntities = await repository.GetByIdsAsync(entities.Select(e => e.Id).ToArray());
            foreach (var entity in entities)
            {
                var dbEntity = dbEntities.FirstOrDefault(dbe => dbe.Id == entity.Id);

                if (dbEntity == null)
                {
                    throw new NotFoundException($"Entity with id {entity.Id} not found");
                }

                if (userIdProvider.GetUserId() != dbEntity.UserId)
                {
                    throw new NotAuthorizedException($"User not authorized to update entity with id {entity.Id}");
                }
            }
            await repository.UpdateRangeAsync(entities);
        }

        private void ValidateThatHasAccess(UE entity)
        {
            var dbEntity = repository.GetById(entity.Id);

            if (dbEntity == null)
            {
                throw new NotFoundException($"Entity with id {entity.Id} not found");
            }

            if (userIdProvider.GetUserId() != dbEntity.UserId)
            {
                throw new NotAuthorizedException($"User not authorized to update entity with id {entity.Id}");
            }

            entity.UserId = dbEntity.UserId;
            entity.CreatedOn = dbEntity.CreatedOn;
            entity.UpdatedOn = DateTime.UtcNow;
        }

        private async Task ValidateThatHasAccessAsync(UE entity)
        {
            var dbEntity = await repository.GetByIdAsync(entity.Id);
            if (dbEntity == null)
            {
                throw new NotFoundException($"Entity with id {entity.Id} not found");
            }
            if (userIdProvider.GetUserId() != dbEntity.UserId)
            {
                throw new NotAuthorizedException($"User not authorized to update entity with id {entity.Id}");
            }

            entity.UserId = dbEntity.UserId;
            entity.CreatedOn = dbEntity.CreatedOn;
            entity.UpdatedOn = DateTime.UtcNow;
        }

        private void ValidateThatHasAccess(IEnumerable<UE> entities)
        {
            var dbEntities = repository.GetByIds(entities.Select(e => e.Id).ToArray());
            foreach (var entity in entities)
            {
                var dbEntity = dbEntities.FirstOrDefault(dbe => dbe.Id == entity.Id);
                if (dbEntity == null)
                {
                    throw new NotFoundException($"Entity with id {entity.Id} not found");
                }

                if (userIdProvider.GetUserId() != dbEntity.UserId)
                {
                    throw new NotAuthorizedException($"User not authorized to update entity with id {entity.Id}");
                }

                entity.UserId = dbEntity.UserId;
                entity.CreatedOn = dbEntity.CreatedOn;
                entity.UpdatedOn = DateTime.UtcNow;
            }
        }

        private async Task ValidateThatHasAccessAsync(IEnumerable<UE> entities)
        {
            var dbEntities = await repository.GetByIdsAsync(entities.Select(e => e.Id).ToArray());
            foreach (var entity in entities)
            {
                var dbEntity = dbEntities.FirstOrDefault(dbe => dbe.Id == entity.Id);
                if (dbEntity == null)
                {
                    throw new NotFoundException($"Entity with id {entity.Id} not found");
                }

                if (userIdProvider.GetUserId() != dbEntity.UserId)
                {
                    throw new NotAuthorizedException($"User not authorized to update entity with id {entity.Id}");
                }

                entity.UserId = dbEntity.UserId;
                entity.CreatedOn = dbEntity.CreatedOn;
                entity.UpdatedOn = DateTime.UtcNow;
            }
        }
    }
}
