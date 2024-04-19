using Microsoft.AspNetCore.Mvc;
using TStuff.Logic.Services;
using TStuff.Model.Data;
using TStuff.Model.Queries;

namespace TStuff.WebApi.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public abstract class CrudController<D> : ControllerBase where D : Document
    {
        protected readonly ICrudService<D> service;

        public CrudController(ICrudService<D> service)
        {
            this.service = service;
        }

        [HttpGet]
        public virtual async Task<ActionResult<QueryResponse<D>>> GetAll([FromQuery] RequestParams queryParameters)
        {
            var documents = await service.GetAllAsync(queryParameters);
            return Ok(documents);
        }

        [HttpGet("{id:length(24)}")]
        public virtual async Task<ActionResult<D>> Get(string id)
        {
            var document = await service.GetByIdAsync(id);

            if (document == null)
            {
                return NotFound();
            }

            return Ok(document);
        }

        [HttpPost]
        public virtual async Task<ActionResult<D>> Create(D document)
        {
            var result = await service.CreateAsync(document);

            return CreatedAtRoute(new { id = result?.Id?.ToString() }, result);
        }

        [HttpPut("{id:length(24)}")]
        public virtual async Task<ActionResult<D>> Update(string id, D document)
        {
            var toUpdate = await service.GetByIdAsync(id);

            if (toUpdate == null)
            {
                return NotFound();
            }

            document.Id = toUpdate.Id;

            await service.UpdateAsync(document);

            return Ok(document);
        }

        [HttpDelete("{id:length(24)}")]
        public virtual async Task<IActionResult> Delete(string id)
        {
            var toDelete = await service.GetByIdAsync(id);

            if (toDelete == null)
            {
                return NotFound();
            }

            await service.DeleteAsync(toDelete.Id);

            return NoContent();
        }
    }
}
