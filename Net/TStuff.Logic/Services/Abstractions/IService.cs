using TStuff.Model.Data;

namespace TStuff.Logic.Services.Abstractions
{
    public interface IService<E> : IReadOnlyService<E> where E : Entity
    {
        void Add(E entity);

        Task AddAsync(E entity);

        void AddRange(IEnumerable<E> entities);

        Task AddRangeAsync(IEnumerable<E> entities);

        void Update(E entity);

        Task UpdateAsync(E entity);

        void UpdateRange(IEnumerable<E> entities);

        Task UpdateRangeAsync(IEnumerable<E> entities);

        void Delete(E entity);

        Task DeleteAsync(E entity);

        Task DeleteRangeAsync(IList<E> entities);
    }
}
