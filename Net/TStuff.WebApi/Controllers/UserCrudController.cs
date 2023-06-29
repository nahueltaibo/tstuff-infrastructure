using Microsoft.AspNetCore.Mvc;
using TStuff.Logic.Services;
using TStuff.Model.Data;

namespace TStuff.WebApi.Controllers
{
	[ApiController]
	[Route("[controller]")]
	public abstract class UserCrudController<T> : ControllerBase where T : Document
	{
		private readonly IUserCrudService<T> service;

		public UserCrudController(IUserCrudService<T> service)
		{
			this.service = service;
		}

		[HttpGet]
		public virtual async Task<ActionResult<IEnumerable<T>>> GetAll()
		{
			var documents = await service.GetAllAsync();
			Response.Headers.Add("X-Total-Count", documents.Count().ToString());
			return Ok(documents);
		}

		[HttpGet("{id:length(24)}")]
		public virtual async Task<ActionResult<T>> Get(string id)
		{
			var document = await service.GetByIdAsync(id);

			if (document == null)
			{
				return NotFound();
			}

			return Ok(document);
		}

		[HttpPost]
		public virtual async Task<ActionResult<T>> Create(T document)
		{
			var result = await service.CreateAsync(document);

			return CreatedAtRoute(new { id = result.Id.ToString() }, result);
		}

		[HttpPut("{id:length(24)}")]
		public virtual async Task<ActionResult<T>> Update(string id, T document)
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
