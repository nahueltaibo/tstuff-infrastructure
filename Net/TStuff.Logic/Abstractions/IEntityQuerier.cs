using TStuff.Model.Data;
using TStuff.Model.Queries;

namespace TStuff.Logic.Services.Abstractions
{
    public interface IEntityQuerier<TEntity> where TEntity : Entity
    {
        Task<QueryResponse<TEntity>> QueryAsync(RequestParameters? parameters = null);
    }
} 