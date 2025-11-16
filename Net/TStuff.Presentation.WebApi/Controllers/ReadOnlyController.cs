using Microsoft.AspNetCore.Mvc;
using TStuff.Application.Abstractions.Services;
using TStuff.Domain.Entities;
using TStuff.Domain.Exceptions;
using TStuff.Domain.Queries;
using TStuff.Presentation.WebApi.Abstractions;

namespace TStuff.Presentation.WebApi.Controllers
{
    public class ReadOnlyController<E> : ControllerBase, IReadOnlyController<E> where E : Entity
    {
        protected readonly IReadOnlyService<E> service;

        public ReadOnlyController(IReadOnlyService<E> service)
        {
            this.service = service;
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

                var result = await this.service.GetByIdAsync(id);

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
