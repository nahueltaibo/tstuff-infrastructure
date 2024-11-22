using TStuff.Data.Repositories.Abstractions;
using TStuff.Logic.Services.Abstractions;
using TStuff.Model.Data;
using TStuff.Model.Exceptions;

namespace TStuff.Logic.EntityOperations
{
    public class EntityCreatorService<TEntity> : IEntityCreator<TEntity>
        where TEntity : Entity
    {
        private readonly IEntityInserter<TEntity> _inserter;
        private readonly IEntityValidator<TEntity>? _validator;

        public EntityCreatorService(IEntityInserter<TEntity> inserter, IEntityValidator<TEntity>? validator = null)
        {
            _inserter = inserter;
            _validator = validator;
        }

        public async Task<TEntity> CreateAsync(TEntity entity, CancellationToken cancellationToken = default)
        {
            if (entity == null)
            {
                throw new BadRequestException($"{typeof(TEntity).Name} cannot be null");
            }

            if (_validator != null)
            {
                await _validator.ValidateAsync(entity);
            }

            await _inserter.AddAsync(entity);

            return entity;
        }

        public async Task CreateRangeAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default)
        {
            if (entities == null)
            {
                throw new BadRequestException($"{typeof(TEntity).Name} collection cannot be null");
            }

            // Validate all entities first
            if (_validator != null)
            {
                await _validator.ValidateRangeAsync(entities);
            }

            // Insert all entities
            foreach (var entity in entities)
            {
                await _inserter.AddAsync(entity);
            }
        }
    }
}