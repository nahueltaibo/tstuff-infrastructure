using Microsoft.AspNetCore.Mvc;
using TStuff.Logic.Services.Abstractions;
using TStuff.Model.Data;
using TStuff.Model.Exceptions;
using TStuff.WebApi.Abstractions;

namespace TStuff.WebApi.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public abstract class CrudController<E> : ReadOnlyController<E>, ICrudController<E> where E : Entity
    {
        private readonly IEntityCreator<E> creator;
        private readonly IEntityUpdater<E> updater;
        private readonly IEntityDeleter<E> deleter;
        private readonly IEntityValidator<E> validator;

        protected CrudController(
            IEntityReader<E> reader,
            IEntityCreator<E> creator,
            IEntityUpdater<E> updater,
            IEntityDeleter<E> deleter,
            IEntityValidator<E> validator,
            IEntityQuerier<E> querier) : base(reader, querier)
        {
            this.creator = creator;
            this.updater = updater;
            this.deleter = deleter;
            this.validator = validator;
        }

        [HttpPut("{id}")]
        public virtual async Task<ActionResult<E>> UpdateAsync(string id, E document)
        {
            var toUpdate = await reader.GetByIdAsync(id);
            if (toUpdate == null)
            {
                throw new NotFoundException($"Entity with id {id} not found");
            }

            document.Id = toUpdate.Id;
            await updater.UpdateAsync(document);
            return Ok(document);
        }

        [HttpDelete("{id}")]
        public virtual async Task<ActionResult> DeleteAsync(string id)
        {
            var toDelete = await reader.GetByIdAsync(id);
            if (toDelete == null)
            {
                throw new NotFoundException($"Entity with id {id} not found");
            }

            await deleter.DeleteAsync(toDelete);
            return NoContent();
        }

        [HttpPost]
        public virtual async Task<ActionResult<E>> CreateAsync(E entity)
        {
            await creator.CreateAsync(entity);
            return CreatedAtRoute(new { id = entity.Id }, entity);
        }
    }
}
