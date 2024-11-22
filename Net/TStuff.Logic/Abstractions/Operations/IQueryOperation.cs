using TStuff.Model.Data;
using TStuff.Model.Queries;

namespace TStuff.Logic.Abstractions.Operations
{
    public interface IQueryOperation<TEntity> where TEntity : Entity
    {
        Task<QueryResponse<TEntity>> QueryAsync(QueryParameters? parameters = null);
    }
}