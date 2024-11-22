using TStuff.Model.Data;

namespace TStuff.Logic.Services.Abstractions
{
    public interface IEntityDeleter<TEntity> where TEntity : class
    {
        Task DeleteAsync(TEntity entity, CancellationToken cancellationToken = default);
        Task DeleteRangeAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default);
    }
} 