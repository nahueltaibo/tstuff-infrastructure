using TStuff.Domain.Entities;

namespace TStuff.Application.Abstractions.Repositories
{
    public interface IReadOnlyRepository<E> where E : Entity
    {
        IQueryable<E> GetAll();

        E? GetById(string id);

        Task<E?> GetByIdAsync(string id);

        Task<IEnumerable<E>> GetByIdsAsync(IEnumerable<string> ids);

        IEnumerable<E> GetByIds(IEnumerable<string> ids);
    }
}
