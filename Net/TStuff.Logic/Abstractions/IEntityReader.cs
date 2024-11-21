using TStuff.Model.Data;

namespace TStuff.Logic.Services.Abstractions
{
    public interface IEntityReader<TEntity> where TEntity : Entity
    {
        IQueryable<TEntity> GetAll();
        Task<TEntity?> GetByIdAsync(string id);
    }
} 