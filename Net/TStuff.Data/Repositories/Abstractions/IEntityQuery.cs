using TStuff.Model.Data;

namespace TStuff.Data.Repositories.Abstractions
{
    public interface IEntityQuery<E> where E : Entity
    {
        IQueryable<E> GetAll();
    }
} 