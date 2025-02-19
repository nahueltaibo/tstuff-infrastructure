using TStuff.Model.Data;
using TStuff.Model.Queries;

namespace TStuff.Application.Abstractions.Services
{
    public interface IReadOnlyService<E> where E : Entity
    {
        Task<IQueryable<E>> GetAllAsync();

        Task<E?> GetByIdAsync(string id);

        Task<QueryResponse<E>> GetAllAsync(QueryParameters? queryParameters = null);
    }
}