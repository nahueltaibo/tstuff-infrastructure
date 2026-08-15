using Microsoft.AspNetCore.Mvc;
using TStuff.Application.Abstractions.Services;
using TStuff.Domain.Entities;
using TStuff.Domain.Exceptions;
using TStuff.Domain.Queries;
using TStuff.Presentation.WebApi.Abstractions;

namespace TStuff.Presentation.WebApi.Controllers
{
    public class UserEntityReadOnlyController<UE> : ControllerBase, IUserEntityReadOnlyController<UE>
        where UE : UserEntity
    {
        protected readonly IUserEntityReadOnlyService<UE> service;

        public UserEntityReadOnlyController(IUserEntityReadOnlyService<UE> service)
        {
            this.service = service;
        }

        [HttpGet("{id}")]
        public virtual async Task<ActionResult<UE?>> GetByIdAsync(string id)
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

        [HttpGet]
        public virtual async Task<ActionResult<QueryResponse<UE>>> GetAllAsync([FromQuery] QueryParameters? queryParameters = null)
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
