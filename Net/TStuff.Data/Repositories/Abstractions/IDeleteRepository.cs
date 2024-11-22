using TStuff.Model.Data;

namespace TStuff.Data.Repositories.Abstractions
{
    public interface IDeleteRepository<E> where E : Entity
    {
        Task DeleteAsync(E entity);
        Task DeleteRangeAsync(IEnumerable<E> entities);
    }
} 