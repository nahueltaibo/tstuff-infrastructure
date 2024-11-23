using TStuff.Model.Data;

namespace TStuff.Data.Repositories.Abstractions
{
    public interface IEntityRemover<E> where E : Entity
    {
        Task DeleteAsync(E entity);
        Task DeleteRangeAsync(IEnumerable<E> entities);
    }
} 