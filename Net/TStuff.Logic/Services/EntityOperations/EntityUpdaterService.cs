using TStuff.Data.Repositories.Abstractions;
using TStuff.Logic.Services.Abstractions;
using TStuff.Model.Data;
using TStuff.Model.Exceptions;

namespace TStuff.Logic.Services.EntityOperations
{
    public class EntityUpdaterService<E> : IEntityUpdater<E> where E : Entity
    {
        private readonly IRepository<E> repository;
        private readonly IEntityValidator<E> validator;

        public EntityUpdaterService(IRepository<E> repository, IEntityValidator<E> validator)
        {
            this.repository = repository;
            this.validator = validator;
        }

        public async Task UpdateAsync(E entity)
        {
            if (entity == null)
            {
                throw new BadRequestException($"{typeof(E).Name} cannot be null");
            }

            if (string.IsNullOrEmpty(entity.Id))
            {
                throw new BadRequestException($"{typeof(E).Name} ID cannot be empty");
            }

            var existingEntity = await repository.GetByIdAsync(entity.Id);
            if (existingEntity == null)
            {
                throw new NotFoundException(typeof(E).Name, entity.Id);
            }

            await validator.ValidateAsync(entity);
            await repository.UpdateAsync(entity);
        }

        public async Task UpdateRangeAsync(IEnumerable<E> entities)
        {
            if (entities == null)
            {
                throw new BadRequestException($"{typeof(E).Name} collection cannot be null");
            }

            var entitiesList = entities.ToList();
            if (!entitiesList.Any())
            {
                throw new BadRequestException($"{typeof(E).Name} collection cannot be empty");
            }

            var ids = entitiesList.Select(e => e.Id).ToList();
            var existingEntities = await repository.GetByIdsAsync(ids);
            var missingIds = ids.Except(existingEntities.Select(e => e.Id));
            
            if (missingIds.Any())
            {
                throw new NotFoundException(typeof(E).Name, missingIds);
            }

            await validator.ValidateRangeAsync(entities);
            await repository.UpdateRangeAsync(entities);
        }
    }
} 