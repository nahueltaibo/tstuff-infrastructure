using PriceTracker.Model;
using System.Linq.Expressions;
using TStuff.Model.Data;
using TStuff.Model.Queries;

namespace TStuff.Data.Repositories
{
	public interface IRepository<D> where D : Document
	{
		IQueryable<D> AsQueryable();

		IEnumerable<D> FilterBy(Expression<Func<D, bool>> filterExpression);

		Task<IEnumerable<Document>> GetAllAsync();

		Task<QueryResponse<D>> FindAsync(QueryParameters queryParameters);

		IEnumerable<TProjected> FilterBy<TProjected>(
			Expression<Func<D, bool>> filterExpression,
			Expression<Func<D, TProjected>> projectionExpression);

		Task<D> FindOneAsync(Expression<Func<D, bool>> filterExpression);

		Task<D> FindByIdAsync(string id);

		Task<D> InsertOneAsync(D document);

		Task InsertManyAsync(ICollection<D> documents);

		Task<D> ReplaceOneAsync(D document);

		Task DeleteOneAsync(Expression<Func<D, bool>> filterExpression);

		Task DeleteByIdAsync(string id);

		Task DeleteManyAsync(Expression<Func<D, bool>> filterExpression);
	}
}
