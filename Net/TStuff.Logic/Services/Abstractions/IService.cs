using TStuff.Model.Data;

namespace TStuff.Logic.Services.Abstractions
{
    public interface IService<E> : IReadOnlyService<E> where E : Entity
    {
        Task AddAsync(E entity);

        Task AddRangeAsync(IEnumerable<E> entities);

        Task UpdateAsync(E entity);

        Task UpdateRangeAsync(IEnumerable<E> entities);

        Task DeleteAsync(E entity);

        Task DeleteRangeAsync(IList<E> entities);
    }
}
