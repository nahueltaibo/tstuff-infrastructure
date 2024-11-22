using TStuff.Model.Data;

namespace TStuff.Logic.Abstractions.Operations
{
    public interface IUpdateOperation<TEntity> where TEntity : class
    {
        Task<TEntity> UpdateAsync(TEntity entity, CancellationToken cancellationToken = default);
        Task UpdateRangeAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default);
    }
}