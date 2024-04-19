using Microsoft.AspNetCore.Mvc;
using TStuff.Logic.Services;
using TStuff.Model.Data;
using TStuff.Model.Queries;

namespace TStuff.WebApi.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public abstract class UserCrudController<UD> : CrudController<UD> where UD : UserDocument
    {
        protected UserCrudController(IUserCrudService<UD> service) : base(service)
        {
        }

        [HttpGet]
        public override async Task<ActionResult<QueryResponse<UD>>> GetAll([FromQuery] RequestParams queryParameters)
        {
            var documents = await service.GetAllAsync(queryParameters);
            return Ok(documents);
        }


        [HttpGet("{id:length(24)}")]
        public override async Task<ActionResult<UD>> Get(string id)
        {
            var document = await service.GetByIdAsync(id);

            if (document == null)
            {
                return NotFound();
            }

            return Ok(document);
        }

        [HttpPost]
        public override async Task<ActionResult<UD>> Create(UD document)
        {
            var result = await service.CreateAsync(document);

            return CreatedAtRoute(new { id = result?.Id?.ToString() }, result);
        }

        [HttpPut("{id:length(24)}")]
        public override async Task<ActionResult<UD>> Update(string id, UD document)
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
        public override async Task<IActionResult> Delete(string id)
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
