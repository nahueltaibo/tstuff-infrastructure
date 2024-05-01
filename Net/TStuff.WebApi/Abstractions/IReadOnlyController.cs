using Microsoft.AspNetCore.Mvc;
using TStuff.Model.Data;
using TStuff.Model.Queries;

namespace TStuff.WebApi.Abstractions
{
    public interface IReadOnlyController<E> where E : Entity
    {
        Task<ActionResult<E?>> GetByIdAsync(int id);

        Task<ActionResult<IEnumerable<E>>> GetAllByIdsAsync(IList<int> ids);

        Task<ActionResult<QueryResponse<E>>> GetAllAsync(RequestParams? queryParameters = null);
    }
}
