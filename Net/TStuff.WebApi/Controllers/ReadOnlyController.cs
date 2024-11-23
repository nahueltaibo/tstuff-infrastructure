using Microsoft.AspNetCore.Mvc;
using TStuff.Logic.Services.Abstractions;
using TStuff.Model.Data;
using TStuff.Model.Exceptions;
using TStuff.Model.Queries;

namespace TStuff.WebApi.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public abstract class ReadOnlyController<E> : ControllerBase where E : Entity
    {
        protected readonly IEntityReader<E> reader;
        protected readonly IEntityQuerier<E> querier;
        protected ReadOnlyController(
            IEntityReader<E> reader,
            IEntityQuerier<E> querier)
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
                // If no query parameters is provided use RequestParameters defaults
                queryParameters = queryParameters ?? new QueryParameters();

                var result = await this.service.GetAllAsync(queryParameters);

                return Ok(result);
            }
            catch (BadRequestException e)
            {
                return BadRequest(e.Message);
            }
        }
    }
}
