using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TStuff.Application.Abstractions.Repositories;
using TStuff.Domain.Entities;

namespace TStuff.Persistance.Sql.Repositories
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
            GetByIdsAsync(IList<int> ids)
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

        public Task<IEnumerable<E>> GetByIdsAsync(IEnumerable<string> ids)
        {
            throw new NotImplementedException();
        }

        public IEnumerable<E> GetByIds(IEnumerable<string> ids)
        {
            throw new NotImplementedException();
        }
    }
}
