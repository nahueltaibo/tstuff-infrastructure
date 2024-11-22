using TStuff.Data.Repositories.Abstractions;
using TStuff.Logic.Abstractions.Operations;
using TStuff.Model.Data;
using TStuff.Model.Exceptions;

namespace TStuff.Logic.EntityOperations
{
    public class CreateOperation<TEntity> : ICreateOperation<TEntity>
        where TEntity : Entity
    {
        protected readonly ICreateRepository<TEntity> createRepository;
        protected readonly IValidateOperation<TEntity>? validator;

        public CreateOperation(ICreateRepository<TEntity> inserter, IValidateOperation<TEntity>? validator = null)
        {
            createRepository = inserter;
            this.validator = validator;
        }

        public async Task<TEntity> CreateAsync(TEntity entity, CancellationToken cancellationToken = default)
        {
            if (entity == null)
            {
                throw new BadRequestException($"{typeof(TEntity).Name} cannot be null");
            }

            if (validator != null)
            {
                await validator.ValidateAsync(entity);
            }

            await createRepository.AddAsync(entity);

            return entity;
        }

        public async Task CreateRangeAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default)
        {
            if (entities == null)
            {
                throw new BadRequestException($"{typeof(TEntity).Name} collection cannot be null");
            }

            // Validate all entities first
            if (validator != null)
            {
                await validator.ValidateRangeAsync(entities);
            }

            // Insert all entities
            foreach (var entity in entities)
            {
                await createRepository.AddAsync(entity);
            }
        }
    }
}