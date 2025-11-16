using TStuff.Domain.Entities;

namespace TStuff.Application.Abstractions.Services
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
