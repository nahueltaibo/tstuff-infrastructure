using TStuff.Model.Data;
using TStuff.Model.Queries;

namespace TStuff.Logic.Services.Abstractions
{
    public interface IEntityReader<E> where E : Entity
    {
        IQueryable<E> GetAll();
        Task<E?> GetByIdAsync(string id);
        Task<QueryResponse<E>> GetAllAsync(RequestParameters? queryParameters = null);
    }
} 