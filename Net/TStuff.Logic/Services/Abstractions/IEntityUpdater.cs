using TStuff.Model.Data;

namespace TStuff.Logic.Services.Abstractions
{
    public interface IEntityUpdater<E> where E : Entity
    {
        Task UpdateAsync(E entity);
        Task UpdateRangeAsync(IEnumerable<E> entities);
    }
} 