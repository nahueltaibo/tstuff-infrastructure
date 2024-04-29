using System.Linq.Expressions;
using TStuff.Model.Data;
using TStuff.Model.Queries;

namespace TStuff.Data.Repositories.Abstractions
{
    public interface IReadOnlyRepository<E> where E : Entity
    {
        E? GetById(int id);

        Task<E?> GetByIdAsync(int id);

        IQueryable<E> GetAll();

        Task<QueryResponse<E>> GetAllAsync(RequestParams? queryParameters = null);
    }
}
