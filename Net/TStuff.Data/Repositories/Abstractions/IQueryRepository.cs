using TStuff.Model.Data;

namespace TStuff.Data.Repositories.Abstractions
{
    public interface IQueryRepository<E> where E : Entity
    {
        IQueryable<E> GetAll();
    }
}