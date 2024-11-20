using TStuff.Data.Repositories.Abstractions;
using TStuff.Logic.Services.Abstractions;
using TStuff.Model.Data;

namespace TStuff.Logic.Services
{
    public class Service<E> : ReadOnlyService<E>, IService<E> where E : Entity
    {
        protected new readonly IRepository<E> repository;

        public Service(IRepository<E> repository) : base(repository)
        {
            this.repository = repository;
        }

        public virtual async Task AddAsync(E entity)
        {
            await repository.AddAsync(entity);
        }

        public virtual async Task AddRangeAsync(IEnumerable<E> entities)
        {
            await repository.AddRangeAsync(entities);
        }

        public virtual async Task DeleteAsync(E entity)
        {
            await repository.DeleteAsync(entity);
        }

        public virtual async Task DeleteRangeAsync(IEnumerable<E> entities)
        {
            await repository.DeleteRangeAsync(entities);
        }

        public virtual async Task UpdateAsync(E entity)
        {
            await repository.UpdateAsync(entity);
        }

        public virtual async Task UpdateRangeAsync(IEnumerable<E> entities)
        {
            await repository.UpdateRangeAsync(entities);
        }
    }
}
