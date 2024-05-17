using TStuff.Model.Data;
using TStuff.Model.Queries;

namespace TStuff.Logic.Services
{
    public interface IReadOnlyService<E> where E : Entity
    {
        IQueryable<E> GetAll();

        E? GetById(string id);

        Task<E?> GetByIdAsync(string id);

        Task<QueryResponse<E>> GetAllAsync(RequestParameters? queryParameters = null);
    }
}