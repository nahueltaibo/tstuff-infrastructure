using TStuff.Model.Data;

namespace TStuff.Logic.Abstractions.Operations
{
    public interface ICreateOperation<TEntity> where TEntity : class
    {
        Task<TEntity> CreateAsync(TEntity entity, CancellationToken cancellationToken = default);
        Task CreateRangeAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default);
    }
}
