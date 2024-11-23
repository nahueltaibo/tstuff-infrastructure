using TStuff.Model.Data;

namespace TStuff.Logic.Services.Abstractions
{
    public interface IReadOnlyService<E> :
        IEntityReader<E>
        where E : Entity
    {
        IQueryable<E> GetAll();

        E? GetById(string id);

        Task<E?> GetByIdAsync(string id);

        Task<QueryResponse<E>> GetAllAsync(QueryParameters? queryParameters = null);
    }
}