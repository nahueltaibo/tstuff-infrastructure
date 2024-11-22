using TStuff.Model.Data;

namespace TStuff.Data.Repositories.Abstractions
{
    public interface IGetRepository<E> where E : Entity
    {
        Task<E?> GetByIdAsync(string id);
        Task<IEnumerable<E>> GetByIdsAsync(IEnumerable<string> ids);
    }
}