using TStuff.Model.Data;

namespace TStuff.Logic.Services.Abstractions
{
    public interface IEntityDeleter<E> where E : Entity
    {
        Task DeleteAsync(E entity);
        Task DeleteRangeAsync(IEnumerable<E> entities);
    }
} 