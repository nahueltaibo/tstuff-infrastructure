using TStuff.Data.Repositories.Abstractions;
using TStuff.Logic.Abstractions.Operations;
using TStuff.Model.Data;
using TStuff.Model.Exceptions;

namespace TStuff.Logic.EntityOperations
{
    public class CreateOperation<TEntity> : ICreateOperation<TEntity>
        where TEntity : Entity
    {
        private readonly ICreateRepository<TEntity> _inserter;
        private readonly IValidateOperation<TEntity>? _validator;

        public CreateOperation(ICreateRepository<TEntity> inserter, IValidateOperation<TEntity>? validator = null)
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