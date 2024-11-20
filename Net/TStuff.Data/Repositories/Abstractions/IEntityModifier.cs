using TStuff.Model.Data;

namespace TStuff.Data.Repositories.Abstractions
{
    public interface IEntityModifier<E> where E : Entity
    {
        Task UpdateAsync(E entity);
        Task UpdateRangeAsync(IEnumerable<E> entities);
    }
} 