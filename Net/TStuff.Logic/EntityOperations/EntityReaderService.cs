using TStuff.Data.Repositories.Abstractions;
using TStuff.Logic.Services.Abstractions;
using TStuff.Model.Data;

namespace TStuff.Logic.EntityOperations
{
    public class EntityReaderService<TEntity> : IEntityReader<TEntity> 
        where TEntity : Entity
    {
        private readonly IEntityQuery<TEntity> _query;
        private readonly IEntityFinder<TEntity> _finder;

        public EntityReaderService(
            IEntityQuery<TEntity> query,
            IEntityFinder<TEntity> finder)
        {
            _query = query;
            _finder = finder;
        }

        public virtual IQueryable<TEntity> GetAll()
        {
            return _query.GetAll();
        }

        public virtual Task<TEntity?> GetByIdAsync(string id)
        {
            return _finder.GetByIdAsync(id);
        }
    }
} 