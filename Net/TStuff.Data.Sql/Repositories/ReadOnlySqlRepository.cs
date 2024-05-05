using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Linq.Expressions;
using System.Reflection;
using TStuff.Data.Repositories.Abstractions;
using TStuff.Model.Data;
using TStuff.Model.Queries;

namespace TStuff.Data.Sql.Repositories
{
    public class ReadOnlySqlRepository<E> : BaseSqlRepository, IReadOnlyRepository<E> where E : Entity
    {
        protected readonly ILogger<ReadOnlySqlRepository<E>> logger;

        public ReadOnlySqlRepository(DbContext context, ILogger<ReadOnlySqlRepository<E>> logger) : base(context)
        {
            this.logger = logger;
        }

        public virtual E? GetById(int id)
        {
            return _context.Set<E>().Find(id);
        }

        public virtual async Task<E?> GetByIdAsync(int id)
        {
            return await _context.Set<E>().FindAsync(id);
        }

        public virtual async Task<IEnumerable<E>> GetByIdsAsync(IList<int> ids)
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
    }
}
