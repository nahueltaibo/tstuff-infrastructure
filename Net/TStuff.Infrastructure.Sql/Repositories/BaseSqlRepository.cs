using Microsoft.EntityFrameworkCore;

namespace TStuff.Persistance.Sql.Repositories
{
    public abstract class BaseSqlRepository
    {
        protected readonly DbContext _context;

        protected BaseSqlRepository(DbContext context)
        {
            _context = context;
        }
    }
}
