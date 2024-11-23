using TStuff.Model.Data;

namespace TStuff.Logic.Services.Abstractions
{
    public interface IEntityCreator<E> where E : Entity
    {
        Task AddAsync(E entity);
        Task AddRangeAsync(IEnumerable<E> entities);
    }
}
