using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using TStuff.Data.Repositories;
using TStuff.Model.Data;
using TStuff.Model.Exceptions;

namespace TStuff.Logic.Services
{
	public class UserCrudService<T> : CrudService<T>, IUserCrudService<T> where T : UserDocument
	{
		private readonly IHttpContextAccessor httpContextAccessor;

		public UserCrudService(IRepository<T> repository, IHttpContextAccessor httpContextAccessor)
			: base(repository)
		{
			this.httpContextAccessor = httpContextAccessor;
		}

		public override Task<T> CreateAsync(T document)
		{
			var userId = GetUserId();

			document.UserId = userId;

			return base.CreateAsync(document);
		}

		public override async Task DeleteAsync(string id)
		{
			//This will validate that the user can in fact access the document
			await GetByIdAsync(id);

			await base.DeleteAsync(id);
		}


		public override Task<IEnumerable<T>> GetAllAsync()
		{
			var userId = GetUserId();

			return Task.FromResult(repository.FilterBy(document => document.UserId == userId));
		}

		public override async Task<T> GetByIdAsync(string id)
		{
			var userId = GetUserId();

			var result = await repository.FindByIdAsync(id);

			if (result.UserId != userId)
			{
				throw new NotAuthorizedException();
			}

			return result;
		}

		public override async Task<T> UpdateAsync(T document)
		{
			// This will validate that the user can in fact access the document
			var result = await GetByIdAsync(document.Id);

			return await base.UpdateAsync(document);
		}


		protected string GetUserId()
		{
			return httpContextAccessor.HttpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
		}
	}
}
