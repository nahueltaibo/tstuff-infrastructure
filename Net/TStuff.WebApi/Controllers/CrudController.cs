using Microsoft.AspNetCore.Mvc;
using TStuff.Logic.Services.Abstractions;
using TStuff.Model.Queries;

namespace TStuff.WebApi.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public abstract class CrudController<Entity> : ControllerBase where Entity : Model.Data.Entity
    {
        protected readonly IService<Entity> service;

        public CrudController(IService<Entity> service)
        {
            this.service = service;
        }

        [HttpGet]
        public virtual async Task<ActionResult<QueryResponse<Entity>>> GetAll([FromQuery] RequestParams queryParameters)
        {
            var documents = await service.GetAllAsync(queryParameters);
            return Ok(documents);
        }

        [HttpGet("{id}")]
        public virtual async Task<ActionResult<Entity>> Get(int id)
        {
            var document = await service.GetByIdAsync(id);

            if (document == null)
            {
                return NotFound();
            }

            return Ok(document);
        }

        [HttpPost]
        public virtual async Task<ActionResult<Entity>> Create(Entity entity)
        {
            await service.AddAsync(entity);

            return CreatedAtRoute(new { id = entity.Id }, entity);
        }

        [HttpPut("{id}")]
        public virtual async Task<ActionResult<Entity>> Update(int id, Entity document)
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
        public virtual async Task<IActionResult> Delete(int id)
        {
            var toDelete = await service.GetByIdAsync(id);

            if (toDelete == null)
            {
                return NotFound();
            }

            await service.DeleteAsync(toDelete);

            return NoContent();
        }
    }
}
