using TStuff.Domain.Entities;
using TStuff.Domain.Queries;

namespace TStuff.Application.Abstractions.Services
{
    public interface IReadOnlyService<E> where E : Entity
    {
        Task<IQueryable<E>> GetAllAsync();

        Task<E?> GetByIdAsync(string id);

        Task<QueryResponse<E>> GetAllAsync(QueryParameters? queryParameters = null);
    }
}
