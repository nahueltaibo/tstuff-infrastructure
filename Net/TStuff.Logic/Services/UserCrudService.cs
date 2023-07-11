using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using TStuff.Data.Repositories;
using TStuff.Model.Data;
using TStuff.Model.Exceptions;
using TStuff.Model.Queries;

namespace TStuff.Logic.Services
{
	public class UserCrudService<UD> : CrudService<UD>, IUserCrudService<UD> where UD : UserDocument
	{
		private readonly IHttpContextAccessor httpContextAccessor;

		public UserCrudService(IRepository<UD> repository, IHttpContextAccessor httpContextAccessor)
			: base(repository)
		{
			this.httpContextAccessor = httpContextAccessor;
		}

		public override Task<UD> CreateAsync(UD userDocument)
		{
			var userId = GetUserId();

			userDocument.UserId = userId;

			return base.CreateAsync(userDocument);
		}

		public override async Task DeleteAsync(string id)
		{
			//This will validate that the user can in fact access the document
			await GetByIdAsync(id);

			await base.DeleteAsync(id);
		}

		public override IEnumerable<UD> GetAllById(IEnumerable<string> ids)
		{
			var userId = GetUserId();

			string[] idsArray = ids.ToArray();

			// Limit the results by the user id
			return repository.FilterBy(d => d.UserId == userId && idsArray.Contains(d.Id));
		}

		public override async Task<QueryResponse<UD>> GetAllAsync(QueryParameters queryParameters)
		{
			var userId = GetUserId();

			return await repository.FindAsync(queryParameters, userId);
			//return Task.FromResult(repository.FilterBy(userDocument => userDocument.UserId == userId));
		}

		public override Task<IEnumerable<UD>> GetAllAsync()
		{
			var userId = GetUserId();

			return Task.FromResult(repository.FilterBy(userDocument => userDocument.UserId == userId));
		}

		public override async Task<UD?> GetByIdAsync(string id)
		{
			var userId = GetUserId();

			var result = await repository.FindByIdAsync(id);

			if (result.UserId != userId)
			{
				throw new NotAuthorizedException();
			}

			return result;
		}

		public override async Task<UD> UpdateAsync(UD document)
		{
			// This will validate that the user can in fact access the document
			var result = await GetByIdAsync(document.Id);

			return await base.UpdateAsync(document);
		}

		public override async Task<IEnumerable<UD>> UpdateManyAsync(IEnumerable<UD> documents)
		{
			var userId = GetUserId();

			if (documents.Any(d => d.UserId != userId))
			{
				throw new NotAuthorizedException();
			}

			// Only allow updating the documents that belong to the logged in user
			return await base.UpdateManyAsync(documents);
		}


		protected string? GetUserId()
		{
			return httpContextAccessor.HttpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
		}
	}
}
