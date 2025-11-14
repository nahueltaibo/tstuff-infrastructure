using Microsoft.AspNetCore.Mvc;
using TStuff.Model.Data;
using TStuff.Model.Queries;

namespace TStuff.Presentation.WebApi.Abstractions
{
    public interface IReadOnlyController<E> where E : Entity
    {
        Task<ActionResult<E?>> GetByIdAsync(string id);

        Task<ActionResult<QueryResponse<E>>> GetAllAsync(QueryParameters? queryParameters = null);
    }
}
