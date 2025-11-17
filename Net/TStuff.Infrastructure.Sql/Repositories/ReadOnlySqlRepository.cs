using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TStuff.Application.Abstractions.Repositories;
using TStuff.Domain.Entities;

namespace TStuff.Data.Sql.Repositories
{
    public class ReadOnlySqlRepository<E> : BaseSqlRepository, IReadOnlyRepository<E> where E : Entity
    {
        protected readonly ILogger<ReadOnlySqlRepository<E>> logger;

        public ReadOnlySqlRepository(DbContext context, ILogger<ReadOnlySqlRepository<E>> logger) : base(context)
        {
            this.logger = logger;
        }

        public virtual E? GetById(string id)
        {
            return _context.Set<E>().Find(id);
        }

        public virtual async Task<E?> GetByIdAsync(string id)
        {
            return await _context.Set<E>().FindAsync(id);
        }

        public virtual async Task<IEnumerable<E>> 
            GetByIdsAsync(IList<string> ids)
        {
            return await _context
                .Set<E>()
                .Where(e => ids.Contains(e.Id))
                .ToListAsync();
        }

        public virtual IQueryable<E> GetAll()
        {
            return _context.Set<E>().AsQueryable();
        }

        public virtual Task<IEnumerable<E>> GetByIdsAsync(IEnumerable<string> ids)
        {
            throw new NotImplementedException("Use GetByIdsAsync(IList<int> ids) instead");
        }

        public virtual IEnumerable<E> GetByIds(IEnumerable<string> ids)
        {
            throw new NotImplementedException("Use GetByIdsAsync(IList<int> ids) instead");
        }

        /// <summary>
        /// Post-process query results after materialization
        /// SQL repositories typically don't need post-processing
        /// </summary>
        public virtual void PostProcessQueryResults(IEnumerable<E> entities)
        {
            // SQL repositories don't have encryption like MongoDB
            // Override in derived classes if needed
        }
    }
}
