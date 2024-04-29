using TStuff.Data.Repositories.Abstractions;
using TStuff.Model.Data;
using TStuff.Model.Queries;

namespace TStuff.Logic.Services
{
    public class ReadOnlyService<E> : IReadOnlyService<E> where E : Entity
    {
        private readonly IReadOnlyRepository<E> repository;

        public ReadOnlyService(IReadOnlyRepository<E> repository)
        {
            this.repository = repository;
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
    }
}