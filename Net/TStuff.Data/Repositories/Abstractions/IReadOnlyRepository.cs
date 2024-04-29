using TStuff.Model.Data;
using TStuff.Model.Queries;

namespace TStuff.Data.Repositories.Abstractions
{
    public interface IReadOnlyRepository<E> where E : Entity
    {
        IQueryable<E> GetAll();

        E? GetById(int id);

        Task<E?> GetByIdAsync(int id);

        Task<IEnumerable<E>> GetByIdsAsync(IList<int> ids);

        Task<QueryResponse<E>> GetAllAsync(RequestParams? queryParameters = null);
    }
}
