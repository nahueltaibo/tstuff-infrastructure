using Microsoft.AspNetCore.Mvc;
using TStuff.Logic.Services;
using TStuff.Model.Data;
using TStuff.Model.Queries;
using TStuff.WebApi.Abstractions;

namespace TStuff.WebApi.Controllers
{
    public class ReadOnlyController<E> : ControllerBase, IReadOnlyController<E> where E : Entity
    {
        private readonly IReadOnlyService<E> service;

        public ReadOnlyController(IReadOnlyService<E> service)
        {
            this.service = service;
        }

        public virtual async Task<ActionResult<E?>> GetByIdAsync(int id)
        {
            if (id == 0)
            {
                return BadRequest("id cannot be empty");
            }

            var result = await this.service.GetByIdAsync(id);

            if (result == null)
            {
                return NotFound();
            }

            return Ok(result);
        }

        public virtual async Task<ActionResult<QueryResponse<E>>> GetAllAsync(RequestParams? queryParameters = null)
        {
            // If no query parameters is provided use RequestParams defaults
            queryParameters = queryParameters ?? new RequestParams();

            var result = await this.service.GetAllAsync(queryParameters);

            return Ok(result);
        }

        public virtual async Task<ActionResult<IEnumerable<E>>> GetAllByIdsAsync(IList<int> ids)
        {
            var result = await this.service.GetByIdsAsync(ids);

            return Ok(result);
        }
    }
}
