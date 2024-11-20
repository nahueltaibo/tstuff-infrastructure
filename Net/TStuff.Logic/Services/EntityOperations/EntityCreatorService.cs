using TStuff.Data.Repositories.Abstractions;
using TStuff.Logic.Services.Abstractions;
using TStuff.Model.Data;
using TStuff.Model.Exceptions;

namespace TStuff.Logic.Services.EntityOperations
{
    public class EntityCreatorService<E> : IEntityCreator<E> where E : Entity
    {
        private readonly IRepository<E> repository;
        private readonly IEntityValidator<E> validator;

        public EntityCreatorService(IRepository<E> repository, IEntityValidator<E> validator)
        {
            this.repository = repository;
            this.validator = validator;
        }

        public async Task AddAsync(E entity)
        {
            if (entity == null)
            {
                throw new BadRequestException($"{typeof(E).Name} cannot be null");
            }

            await validator.ValidateAsync(entity);
            await repository.AddAsync(entity);
        }

        public async Task AddRangeAsync(IEnumerable<E> entities)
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

            await validator.ValidateRangeAsync(entities);
            await repository.AddRangeAsync(entities);
        }
    }
} 