using Microsoft.AspNetCore.Mvc;
using TStuff.Domain.Entities;
using TStuff.Domain.Queries;

namespace TStuff.Presentation.WebApi.Abstractions
{
    public interface IReadOnlyController<E> where E : Entity
    {
        Task<ActionResult<E?>> GetByIdAsync(string id);

        Task<ActionResult<QueryResponse<E>>> GetAllAsync(QueryParameters? queryParameters = null);
    }
}
