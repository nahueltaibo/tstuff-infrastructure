using TStuff.Data.Repositories.Abstractions;
using TStuff.Logic.Services.Abstractions;
using TStuff.Model.Data;

namespace TStuff.Logic.Services.EntityOperations
{
    public class EntityDeleterService<E> : IEntityDeleter<E> where E : Entity
    {
        private readonly IRepository<E> repository;

        public EntityDeleterService(IRepository<E> repository)
        {
            this.repository = repository;
        }

        public async Task DeleteAsync(E entity)
        {
            await repository.DeleteAsync(entity);
        }

        public async Task DeleteRangeAsync(IEnumerable<E> entities)
        {
            await repository.DeleteRangeAsync(entities);
        }
    }
} 