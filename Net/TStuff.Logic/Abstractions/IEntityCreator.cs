using TStuff.Model.Data;

namespace TStuff.Logic.Services.Abstractions
{
    public interface IEntityCreator<TEntity> where TEntity : class
    {
        Task<TEntity> CreateAsync(TEntity entity, CancellationToken cancellationToken = default);
        Task CreateRangeAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default);
    }
}
