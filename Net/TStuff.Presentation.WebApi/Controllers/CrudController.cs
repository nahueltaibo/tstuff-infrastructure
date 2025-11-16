using Microsoft.AspNetCore.Mvc;
using TStuff.Application.Abstractions.Services;
using TStuff.Domain.Entities;
using TStuff.Domain.Exceptions;
using TStuff.Presentation.WebApi.Abstractions;

namespace TStuff.Presentation.WebApi.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class CrudController<E> : ReadOnlyController<E>, ICrudController<E> where E : Entity
    {
        protected new readonly IService<E> service;

        public CrudController(IService<E> service) : base(service)
        {
            this.service = service;
        }

        [HttpPut("{id}")]
        public virtual async Task<ActionResult<E>> UpdateAsync(string id, E document)
        {
            try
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
            catch (BadRequestException e)
            {
                return BadRequest(e.Message);
            }
        }

        [HttpDelete("{id}")]
        public virtual async Task<ActionResult> DeleteAsync(string id)
        {
            try
            {
                var toDelete = await service.GetByIdAsync(id);

                if (toDelete == null)
                {
                    return NotFound();
                }

                await service.DeleteAsync(toDelete);

                return NoContent();
            }
            catch (BadRequestException e)
            {
                return BadRequest(e.Message);
            }
        }

        [HttpPost]
        public virtual async Task<ActionResult<E>> CreateAsync(E entity)
        {
            try
            {
                await service.AddAsync(entity);

                return CreatedAtRoute(new { id = entity.Id }, entity);
            }
            catch (BadRequestException e)
            {
                return BadRequest(e.Message);
            }
        }
    }
}
