using TStuff.Model.Data;

namespace TStuff.Logic.Abstractions.Operations
{
    public interface IReadOperation<TEntity> where TEntity : Entity
    {
        IQueryable<TEntity> GetAll();
        Task<TEntity?> GetByIdAsync(string id);
    }
}