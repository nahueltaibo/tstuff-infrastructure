using TStuff.Model.Data;

namespace TStuff.Data.Repositories.Abstractions
{
    public interface ICreateRepository<E> where E : Entity
    {
        Task AddAsync(E entity);
        Task AddRangeAsync(IEnumerable<E> entities);
    }
}