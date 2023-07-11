using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using TStuff.Data.Repositories;
using TStuff.Model.Data;
using TStuff.Model.Queries;

namespace TStuff.Logic.Services
{
	public class CrudService<D> : ICrudService<D> where D : Document
	{
		protected readonly IRepository<D> repository;

		public CrudService(IRepository<D> repository)
		{
			this.repository = repository;
		}

		public virtual async Task<D> CreateAsync(D document)
		{
			return await repository.InsertOneAsync(document);
		}

		public virtual async Task<IEnumerable<D>> GetAllAsync()
		{
			return await Task.FromResult(repository.AsQueryable());
		}

		public virtual IEnumerable<D> GetAllById(IEnumerable<string> ids)
		{
			string[] idsArray = ids.ToArray();
			return repository.FilterBy(d => idsArray.Contains(d.Id));
		}

		public virtual async Task<QueryResponse<D>> GetAllAsync(QueryParameters queryParameters)
		{
			return await repository.FindAsync(queryParameters);
		}

		public virtual async Task<D?> GetByIdAsync(string id)
		{
			var result = await repository.FindByIdAsync(id);

			return result;
		}

		public async Task<D?> GetOneAsync(Expression<Func<D, bool>> value)
		{
			var result = await repository.FindOneAsync(value);

			return result;
		}

		public virtual async Task<D> UpdateAsync(D document)
		{
			return await repository.ReplaceOneAsync(document);
		}

		public virtual async Task<IEnumerable<D>> UpdateManyAsync(IEnumerable<D> documents)
		{
			return await this.repository.ReplaceManyAsync(documents);
		}

		public virtual async Task DeleteAsync(D document)
		{
			await this.DeleteAsync(document.Id);
		}

		public virtual async Task DeleteAsync(string id)
		{
			await repository.DeleteByIdAsync(id);
		}
	}
}
