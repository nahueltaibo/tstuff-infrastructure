using TStuff.Model.Data;
using TStuff.Model.Queries;

namespace TStuff.Logic.Services.Abstractions
{
    public interface IQueryStrategy<E> where E : Entity
    {
        IQueryable<E> ApplyQuery(IQueryable<E> query, RequestParameters parameters);
    }
} 