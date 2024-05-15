using Microsoft.AspNetCore.Mvc;
using TStuff.Logic.Services.Abstractions;
using TStuff.Model.Data;
using TStuff.WebApi.Abstractions;

namespace TStuff.WebApi.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public abstract class UserEntityCrudController<UE> : UserEntityReadOnlyController<UE>, IUserEntityCrudController<UE>
        where UE : UserEntity
    {
        protected new readonly IUserEntityService<UE> service;

        protected UserEntityCrudController(IUserEntityService<UE> service) : base(service)
        {
            this.service = service;
        }

        [HttpPut("{id}")]
        public virtual async Task<ActionResult<UE>> UpdateAsync(string id, UE document)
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

        [HttpDelete("{id}")]
        public virtual async Task<ActionResult> DeleteAsync(string id)
        {
            var toDelete = await service.GetByIdAsync(id);

            if (toDelete == null)
            {
                return NotFound();
            }

            await service.DeleteAsync(toDelete);

            return NoContent();
        }

        [HttpPost]
        public virtual async Task<ActionResult<UE>> CreateAsync(UE entity)
        {
            await service.AddAsync(entity);

            return CreatedAtRoute(new { id = entity.Id }, entity);
        }
    }
}
