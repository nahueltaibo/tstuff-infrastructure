using TStuff.Model.Data;

namespace TStuff.Logic.Abstractions.Operations
{
    public interface IDeleteOperation<TEntity> where TEntity : class
    {
        Task DeleteAsync(TEntity entity, CancellationToken cancellationToken = default);
        Task DeleteRangeAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default);
    }
}