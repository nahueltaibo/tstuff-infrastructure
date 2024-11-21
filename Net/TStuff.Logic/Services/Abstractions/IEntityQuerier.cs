using TStuff.Model.Data;
using TStuff.Model.Queries;

namespace TStuff.Logic.Services.Abstractions
{
    public interface IEntityQuerier<E> where E : Entity
    {
        Task<QueryResponse<E>> QueryAsync(RequestParameters? parameters = null);
    }
} 