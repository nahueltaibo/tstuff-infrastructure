using Microsoft.AspNetCore.Mvc;
using TStuff.Logic.Abstractions.Operations;
using TStuff.Model.Data;
using TStuff.Model.Exceptions;
using TStuff.WebApi.Abstractions;

namespace TStuff.WebApi.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public abstract class CrudController<E> : ReadOnlyController<E>, ICrudController<E> where E : Entity
    {
        private readonly ICreateOperation<E> creator;
        private readonly IUpdateOperation<E> updater;
        private readonly IDeleteOperation<E> deleter;
        private readonly IValidateOperation<E> validator;

        protected CrudController(
            IReadOperation<E> reader,
            ICreateOperation<E> creator,
            IUpdateOperation<E> updater,
            IDeleteOperation<E> deleter,
            IValidateOperation<E> validator,
            IQueryOperation<E> querier) : base(reader, querier)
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
