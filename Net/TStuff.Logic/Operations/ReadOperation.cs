using TStuff.Data.Repositories.Abstractions;
using TStuff.Logic.Abstractions.Operations;
using TStuff.Model.Data;

namespace TStuff.Logic.EntityOperations
{
    public class ReadOperation<TEntity> : IReadOperation<TEntity> 
        where TEntity : Entity
    {
        protected readonly IQueryRepository<TEntity> _query;
        protected readonly IReadRepository<TEntity> _finder;

        public ReadOperation(
            IQueryRepository<TEntity> query,
            IReadRepository<TEntity> finder)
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
            return _finder.ReadByIdAsync(id);
        }
    }
} 