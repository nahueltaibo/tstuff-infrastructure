using Microsoft.EntityFrameworkCore;
using TStuff.Domain.Entities;

namespace TStuff.Persistance.Sql
{
    public class BaseDbContext : DbContext
    {
        protected BaseDbContext()
        {
        }

        public BaseDbContext(DbContextOptions options) : base(options)
        {
        }

        public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        {
            DateTime currentDateTime = DateTime.UtcNow;

            // get all the entities in the change tracker - this could be optimized
            // to fetch only the entities with "State == added" if that's the only 
            // case you want to handle
            var entities = ChangeTracker.Entries<Entity>();

            // handle newly added entities
            foreach (var entity in entities.Where(e => (e.State == EntityState.Added)))
            {
                // set the CreatedOn field to the current date&time
                entity.Entity.CreatedOn = currentDateTime;
                entity.Entity.UpdatedOn = currentDateTime;
            }

            foreach (var entity in entities.Where(e => (e.State == EntityState.Modified)))
            {
                // set the UpdatedOn field to the current date&time
                entity.Entity.UpdatedOn = currentDateTime;
            }

            return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        public override int SaveChanges()
        {
            DateTime currentDateTime = DateTime.UtcNow;

            // get all the entities in the change tracker - this could be optimized
            // to fetch only the entities with "State == added" if that's the only 
            // case you want to handle
            var entities = ChangeTracker.Entries<Entity>();

            // handle newly added entities
            foreach (var entity in entities.Where(e => (e.State == EntityState.Added)))
            {
                // set the CreatedOn field to the current date&time
                entity.Entity.CreatedOn = currentDateTime;
                entity.Entity.UpdatedOn = currentDateTime;
            }

            foreach (var entity in entities.Where(e => (e.State == EntityState.Modified)))
            {
                // set the UpdatedOn field to the current date&time
                entity.Entity.UpdatedOn = currentDateTime;
            }

            // to the actual saving of the data
            return base.SaveChanges();
        }
    }
}
