using TStuff.Data.Repositories.Abstractions;
using TStuff.Logic.Abstractions.Operations;
using TStuff.Model.Data;

namespace TStuff.Logic.EntityOperations
{
    public class ReadOperation<TEntity> : IReadOperation<TEntity> 
        where TEntity : Entity
    {
        private readonly IQueryRepository<TEntity> _query;
        private readonly IGetRepository<TEntity> _finder;

        public ReadOperation(
            IQueryRepository<TEntity> query,
            IGetRepository<TEntity> finder)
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