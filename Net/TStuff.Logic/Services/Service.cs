using TStuff.Data.Repositories.Abstractions;
using TStuff.Logic.Services.Abstractions;
using TStuff.Model.Data;
using TStuff.Model.Queries;

namespace TStuff.Logic.Services
{
    public class Service<E> : IService<E> where E : Entity
    {
        protected readonly IRepository<E> repository;

        public Service(IRepository<E> repository)
        {
            this.repository = repository;
        }

        public void Add(E entity)
        {
            repository.Add(entity);
        }

        public Task AddAsync(E entity)
        {
            return repository.AddAsync(entity);
        }

        public void AddRange(IEnumerable<E> entities)
        {
            repository.AddRange(entities);
        }

        public Task AddRangeAsync(IEnumerable<E> entities)
        {
            return repository.AddRangeAsync(entities);
        }

        public void Delete(E entity)
        {
            repository.Delete(entity);
        }

        public Task DeleteAsync(E entity)
        {
            return repository.DeleteAsync(entity);
        }

        public Task DeleteRangeAsync(IList<E> entities)
        {
            return repository.DeleteRangeAsync(entities);
        }

        public IQueryable<E> GetAll()
        {
            return repository.GetAll();
        }

        public Task<QueryResponse<E>> GetAllAsync(RequestParams? queryParameters = null)
        {
            return repository.GetAllAsync(queryParameters);
        }

        public E? GetById(int id)
        {
            return repository.GetById(id);
        }

        public Task<E?> GetByIdAsync(int id)
        {
            return repository.GetByIdAsync(id);
        }

        public Task<IEnumerable<E>> GetByIdsAsync(IList<int> ids)
        {
            return repository.GetByIdsAsync(ids);
        }

        public void Update(E entity)
        {
            repository.Update(entity);
        }

        public Task UpdateAsync(E entity)
        {
            return repository.UpdateAsync(entity);
        }

        public void UpdateRange(IEnumerable<E> entities)
        {
            repository.UpdateRange(entities);
        }

        public Task UpdateRangeAsync(IEnumerable<E> entities)
        {
            return repository.UpdateRangeAsync(entities);
        }
    }
}
