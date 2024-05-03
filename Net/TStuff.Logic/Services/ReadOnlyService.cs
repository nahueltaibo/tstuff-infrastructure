using TStuff.Data.Repositories.Abstractions;
using TStuff.Model.Data;
using TStuff.Model.Queries;

namespace TStuff.Logic.Services
{
    public class ReadOnlyService<E> : IReadOnlyService<E> where E : Entity
    {
        protected readonly IReadOnlyRepository<E> repository;

        public ReadOnlyService(IReadOnlyRepository<E> repository)
        {
            this.repository = repository;
        }

        public virtual IQueryable<E> GetAll()
        {
            return repository.GetAll();
        }

        public virtual Task<QueryResponse<E>> GetAllAsync(RequestParams? queryParameters = null)
        {
            return repository.GetAllAsync(queryParameters);
        }

        public virtual E? GetById(int id)
        {
            return repository.GetById(id);
        }

        public virtual Task<E?> GetByIdAsync(int id)
        {
            return repository.GetByIdAsync(id);
        }
    }
}