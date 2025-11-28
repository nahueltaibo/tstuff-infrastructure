using TStuff.Application.Abstractions.Data.Repositories;
using TStuff.Application.Abstractions.Services;
using TStuff.Domain.Entities;

namespace TStuff.Application.Services
{
    public class Service<E> : ReadOnlyService<E>, IService<E> where E : Entity
    {
        protected new readonly IRepository<E> repository;

        public Service(IRepository<E> repository) : base(repository)
        {
            this.repository = repository;
        }

        public virtual void Add(E entity)
        {
            repository.Add(entity);
        }

        public virtual async Task AddAsync(E entity)
        {
            await repository.AddAsync(entity);
        }

        public virtual void AddRange(IEnumerable<E> entities)
        {
            repository.AddRange(entities);
        }

        public virtual async Task AddRangeAsync(IEnumerable<E> entities)
        {
            await repository.AddRangeAsync(entities);
        }

        public virtual void Delete(E entity)
        {
            repository.Delete(entity);
        }

        public virtual async Task DeleteAsync(E entity)
        {
            await repository.DeleteAsync(entity);
        }

        public virtual async Task DeleteRangeAsync(IList<E> entities)
        {
            await repository.DeleteRangeAsync(entities);
        }

        public virtual void Update(E entity)
        {
            repository.Update(entity);
        }

        public virtual async Task UpdateAsync(E entity)
        {
            await repository.UpdateAsync(entity);
        }

        public virtual void UpdateRange(IEnumerable<E> entities)
        {
            repository.UpdateRange(entities);
        }

        public virtual async Task UpdateRangeAsync(IEnumerable<E> entities)
        {
            await repository.UpdateRangeAsync(entities);
        }
    }
}
