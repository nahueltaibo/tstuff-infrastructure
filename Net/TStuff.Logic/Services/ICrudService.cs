using System.Linq.Expressions;
using TStuff.Model.Data;
using TStuff.Model.Queries;

namespace TStuff.Logic.Services
{
	public interface ICrudService<D> where D : Document
	{
		Task<IEnumerable<D>> GetAllAsync();

		/// <summary>
		/// Gets all documents with the given ids
		/// </summary>
		/// <param name="ids"></param>
		/// <returns></returns>
		IEnumerable<D> GetAllById(IEnumerable<string> ids);

		Task<QueryResponse<D>> GetAllAsync(QueryParameters queryParameters);

		Task<D?> GetByIdAsync(string id);

		Task<D?> GetOneAsync(Expression<Func<D, bool>> value);

		Task<D> CreateAsync(D document);

		Task<D> UpdateAsync(D document);

		Task<IEnumerable<D>> UpdateManyAsync(IEnumerable<D> documents);

		Task DeleteAsync(D document);

		Task DeleteAsync(string id);
	}
}