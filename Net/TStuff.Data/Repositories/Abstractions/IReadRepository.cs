using TStuff.Model.Data;

namespace TStuff.Data.Repositories.Abstractions
{
    public interface IReadRepository<E> where E : Entity
    {
        Task<E?> ReadByIdAsync(string id);
        Task<IEnumerable<E>> ReadByIdsAsync(IEnumerable<string> ids);
    }
}