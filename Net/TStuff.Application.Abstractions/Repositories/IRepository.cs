using System.Linq.Expressions;
using TStuff.Domain.Entities;

namespace TStuff.Application.Abstractions.Repositories
{
    public interface IRepository<E> : IReadOnlyRepository<E> where E : Entity
    {
        void Add(E entity);

        Task AddAsync(E entity);

        void AddRange(IEnumerable<E> entities);

        Task AddRangeAsync(IEnumerable<E> entities);

        void Update(E entity);

        Task UpdateAsync(E entity);

        void UpdateRange(IEnumerable<E> entities);

        Task UpdateRangeAsync(IEnumerable<E> entities);

        Task UpsertAsync(E entity);

        Task UpsertRangeAsync(IEnumerable<E> entities);

        void Delete(E entity);

        Task DeleteAsync(E entity);

        Task DeleteRangeAsync(IEnumerable<E> entities);

        Task DeleteRangeAsync(IEnumerable<string> entityIds);
    }
}
