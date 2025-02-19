using Microsoft.AspNetCore.Mvc;
using TStuff.Application.Abstractions.Services;
using TStuff.Model.Data;
using TStuff.Model.Exceptions;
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

            try
            {
                await service.UpdateAsync(document);
                return Ok(document);
            }
            catch (NotAuthorizedException ex)
            {
                return Unauthorized(ex.Message);
            }
        }

        [HttpDelete("{id}")]
        public virtual async Task<ActionResult> DeleteAsync(string id)
        {
            var toDelete = await service.GetByIdAsync(id);

            if (toDelete == null)
            {
                return NotFound();
            }

            try
            {
                await service.DeleteAsync(toDelete);
                return NoContent();
            }
            catch (NotAuthorizedException ex)
            {
                return Unauthorized(ex.Message);
            }
        }

        [HttpPost]
        public virtual async Task<ActionResult<UE>> CreateAsync(UE entity)
        {
            try
            {
                await service.AddAsync(entity);
                return CreatedAtRoute(new { id = entity.Id }, entity);
            }
            catch (NotAuthorizedException ex)
            {
                return Unauthorized(ex.Message);
            }
        }
    }
}
