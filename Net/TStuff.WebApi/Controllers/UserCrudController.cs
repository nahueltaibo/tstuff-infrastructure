using Microsoft.AspNetCore.Mvc;
using TStuff.Logic.Services.Abstractions;
using TStuff.Model.Data;
using TStuff.Model.Queries;

namespace TStuff.WebApi.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public abstract class UserCrudController<UE> : CrudController<UE> where UE : UserEntity
    {
        protected UserCrudController(IUserSpecificService<UE> service) : base(service)
        {
        }

        [HttpGet]
        public override async Task<ActionResult<QueryResponse<UE>>> GetAll([FromQuery] RequestParams queryParameters)
        {
            var documents = await service.GetAllAsync(queryParameters);
            return Ok(documents);
        }

        [HttpGet("{id:length(24)}")]
        public override async Task<ActionResult<UE>> Get(int id)
        {
            var document = await service.GetByIdAsync(id);

            if (document == null)
            {
                return NotFound();
            }

            return Ok(document);
        }

        [HttpPost]
        public override async Task<ActionResult<UE>> Create(UE entity)
        {
            await service.AddAsync(entity);

            return CreatedAtRoute(new { id = entity.Id }, entity);
        }

        [HttpPut("{id:length(24)}")]
        public override async Task<ActionResult<UE>> Update(int id, UE entity)
        {
            var toUpdate = await service.GetByIdAsync(id);

            if (toUpdate == null)
            {
                return NotFound();
            }

            entity.Id = toUpdate.Id;

            await service.UpdateAsync(entity);

            return Ok(entity);
        }

        [HttpDelete("{id:length(24)}")]
        public override async Task<IActionResult> Delete(int id)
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
