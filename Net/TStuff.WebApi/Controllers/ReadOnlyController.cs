using Microsoft.AspNetCore.Mvc;
using TStuff.Logic.Services.Abstractions;
using TStuff.Model.Data;
using TStuff.Model.Exceptions;
using TStuff.Model.Queries;
using TStuff.WebApi.Abstractions;

namespace TStuff.WebApi.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public abstract class ReadOnlyController<E> : ControllerBase where E : Entity
    {
        protected readonly IEntityReader<E> reader;

        protected ReadOnlyController(
            IEntityReader<E> reader)
        {
            this.reader = reader;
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
        public virtual async Task<ActionResult<QueryResponse<E>>> GetAllAsync([FromQuery] RequestParameters? queryParameters = null)
        {
            try
            {
                var result = await reader.GetAllAsync(queryParameters);
                return Ok(result);
            }
            catch (BadRequestException e)
            {
                return BadRequest(e.Message);
            }
        }
    }
}
