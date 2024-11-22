using TStuff.Data.Repositories.Abstractions;
using TStuff.Logic.Services.Abstractions;
using TStuff.Model.Data;
using TStuff.Model.Exceptions;

namespace TStuff.Logic.EntityOperations
{
    public class EntityUpdaterService<TEntity> : IEntityUpdater<TEntity>
        where TEntity : Entity
    {
        private readonly IEntityModifier<TEntity> _modifier;
        private readonly IEntityFinder<TEntity> _finder;
        private readonly IEntityValidator<TEntity>? _validator;

        public EntityUpdaterService(
            IEntityModifier<TEntity> modifier,
            IEntityFinder<TEntity> finder,
            IEntityValidator<TEntity>? validator = null)
        {
            _modifier = modifier;
            _finder = finder;
            _validator = validator;
        }

        public async Task<TEntity> UpdateAsync(TEntity entity, CancellationToken cancellationToken = default)
        {
            if (entity == null)
            {
                throw new BadRequestException($"{typeof(TEntity).Name} cannot be null");
            }

            if (string.IsNullOrEmpty(entity.Id))
            {
                throw new BadRequestException($"{typeof(TEntity).Name} ID cannot be empty");
            }

            var existingEntity = await _finder.GetByIdAsync(entity.Id);
            if (existingEntity == null)
            {
                throw new NotFoundException(typeof(TEntity).Name, entity.Id);
            }

            if (_validator != null)
            {
                await _validator.ValidateAsync(entity);
            }

            await _modifier.UpdateAsync(entity);

            return entity;
        }

        public async Task UpdateRangeAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default)
        {
            if (entities == null)
            {
                throw new BadRequestException($"{typeof(TEntity).Name} collection cannot be null");
            }

            var entitiesList = entities.ToList();

            // Validate IDs
            foreach (var entity in entitiesList)
            {
                if (string.IsNullOrEmpty(entity.Id))
                {
                    throw new BadRequestException($"{typeof(TEntity).Name} ID cannot be empty");
                }
            }

            // Check if all entities exist
            foreach (var entity in entitiesList)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var existingEntity = await _finder.GetByIdAsync(entity.Id);
                if (existingEntity == null)
                {
                    throw new NotFoundException(typeof(TEntity).Name, entity.Id);
                }
            }

            // Only validate if validator is provided
            if (_validator != null)
            {
                await _validator.ValidateRangeAsync(entitiesList);
            }

            // Update all entities
            foreach (var entity in entitiesList)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await _modifier.UpdateAsync(entity);
            }
        }
    }
}