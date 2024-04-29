using Microsoft.EntityFrameworkCore;

namespace TStuff.Data.Sql
{
    public abstract class BaseSqlRepository
    {
        protected readonly DbContext _context;

        protected BaseSqlRepository(DbContext context)
        {
            this._context = context;
        }
    }
}
