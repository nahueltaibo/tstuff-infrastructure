using MongoDB.Driver;
using System.Linq.Expressions;
using TStuff.Model.Data;
using TStuff.Model.Queries;

namespace TStuff.Data.Repositories
{
	public interface IRepository<D> where D : Document
	{
		IQueryable<D> AsQueryable();

		Task<IEnumerable<Document>> GetAllAsync();

		/// <summary>
		/// Filters results respecting the received queryParameters.
		/// If a userId is provided, it also filters by userId
		/// </summary>
		/// <param name="queryParameters">Parameters used to filter the data</param>
		/// <param name="userId">Will only return elements that belong to the associated user</param>
		/// <returns></returns>
		public Task<QueryResponse<D>> FindAsync(
			FilterDefinition<D>? filter = null,
			SortDefinition<D>? sort = null,
			int page = 1,
			int pageSize = 50);

		Task<D> FindOneAsync(Expression<Func<D, bool>> filterExpression);

		Task<D> FindByIdAsync(string id);

		Task<D> InsertOneAsync(D document);

		Task InsertManyAsync(ICollection<D> documents);

		Task<D> ReplaceOneAsync(D document);

		/// <summary>
		/// Bulk operation that updates all provided documents finding them by their <see cref="Document.Id"/>
		/// </summary>
		/// <param name="documents">The documents to delete</param>
		Task<IEnumerable<D>> ReplaceManyAsync(IEnumerable<D> documents);

		Task DeleteOneAsync(Expression<Func<D, bool>> filterExpression);

		Task DeleteByIdAsync(string id);

		/// <summary>
		/// Bulk operation that deletes all provided documents finding them by their <see cref="Document.Id"/>
		/// </summary>
		/// <param name="documents">The documents to delete</param>
		Task DeleteManyAsync(IEnumerable<D> documents);

		Task DeleteManyAsync(Expression<Func<D, bool>> filterExpression);
	}
}
