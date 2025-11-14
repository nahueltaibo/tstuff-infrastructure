using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TStuff.Application.Abstractions.Repositories;
using TStuff.Domain.Entities;

namespace TStuff.Persistance.Sql.Repositories
{
    public class SqlRepository<E> : ReadOnlySqlRepository<E>, IRepository<E> where E : Entity
    {
        public SqlRepository(DbContext context, ILogger<SqlRepository<E>> logger) : base(context, logger)
        {
        }

        public virtual void Add(E entity)
        {
            _context.Set<E>().Add(entity);
            _context.SaveChanges();
        }

        public virtual async Task AddAsync(E entity)
        {
            _context.Set<E>().Add(entity);

            await _context.SaveChangesAsync();
        }

        public virtual void AddRange(IEnumerable<E> entities)
        {
            _context.Set<E>().AddRange(entities);
            _context.SaveChanges();
        }

        public virtual async Task AddRangeAsync(IEnumerable<E> entities)
        {
            _context.Set<E>().AddRange(entities);
            await _context.SaveChangesAsync();
        }

        public virtual void Update(E entity)
        {
            _context.Set<E>().Update(entity);
            _context.SaveChanges();
        }

        public virtual async Task UpdateAsync(E entity)
        {
            _context.Set<E>().Update(entity);
            await _context.SaveChangesAsync();
        }

        public virtual void UpdateRange(IEnumerable<E> entities)
        {
            foreach (var entity in entities)
            {
                _context.Entry(entity).State = EntityState.Modified;
            }

            _context.SaveChanges();
        }

        public virtual async Task UpdateRangeAsync(IEnumerable<E> entities)
        {
            foreach (var entity in entities)
            {
                _context.Entry(entity).State = EntityState.Modified;
            }

            await _context.SaveChangesAsync();
        }

        public virtual void Delete(E entity)
        {
            _context.Set<E>().Remove(entity);
            _context.SaveChanges();
        }

        public virtual async Task DeleteAsync(E entity)
        {
            _context.Set<E>().Remove(entity);
            await _context.SaveChangesAsync();
        }

        public virtual async Task DeleteRangeAsync(IEnumerable<E> entities)
        {
            foreach (var entity in entities)
            {
                _context.Set<E>().Remove(entity);
            }

            await _context.SaveChangesAsync();
        }
    }
}
