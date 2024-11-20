using TStuff.Data.Repositories.Abstractions;
using TStuff.Logic.Services.Abstractions;
using TStuff.Model.Data;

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
            await validator.ValidateAsync(entity);
            await repository.UpdateAsync(entity);
        }

        public async Task UpdateRangeAsync(IEnumerable<E> entities)
        {
            await validator.ValidateRangeAsync(entities);
            await repository.UpdateRangeAsync(entities);
        }
    }
} 