using Microsoft.AspNetCore.Mvc;
using TStuff.Logic.Abstractions.Operations;
using TStuff.Model.Data;
using TStuff.Model.Exceptions;
using TStuff.Model.Queries;

namespace TStuff.WebApi.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public abstract class ReadOnlyController<E> : ControllerBase where E : Entity
    {
        protected readonly IReadOperation<E> reader;
        protected readonly IQueryOperation<E> querier;
        protected ReadOnlyController(
            IReadOperation<E> reader,
            IQueryOperation<E> querier)
        {
            this.reader = reader;
            this.querier = querier;
        }

        [HttpGet("{id}")]
        public virtual async Task<ActionResult<E?>> GetByIdAsync(string id)
        {
            try
            {
                if (string.IsNullOrEmpty(id))
                {
                    return BadRequest("id cannot be empty");
                }

                var result = await reader.GetByIdAsync(id);

                if (result == null)
                {
                    return NotFound();
                }

                return Ok(result);
            }
            catch (BadRequestException e)
            {
                return BadRequest(e.Message);
            }
        }

        [HttpGet]
        public virtual async Task<ActionResult<QueryResponse<E>>> GetAllAsync([FromQuery] QueryParameters? queryParameters = null)
        {
            try
            {
                var result = await querier.QueryAsync(queryParameters);
                return Ok(result);
            }
            catch (BadRequestException e)
            {
                return BadRequest(e.Message);
            }
        }
    }
}
