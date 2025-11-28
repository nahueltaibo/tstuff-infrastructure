using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using TStuff.Domain.Entities;

namespace TStuff.Infrastructure.Data.Postgres.Configuration
{
    /// <summary>
    /// Base DbContext for TStuff applications using PostgreSQL.
    /// Inherit from this class and add your DbSet properties to register entities.
    /// </summary>
    public abstract class TStuffDbContext : DbContext
    {
        protected TStuffDbContext(DbContextOptions options) : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure all Entity-derived types using Select for clarity
            var entityTypes = modelBuilder.Model.GetEntityTypes()
                .Select(et => new { EntityType = et, ClrType = et.ClrType })
                .Where(x => typeof(Entity).IsAssignableFrom(x.ClrType) && !x.ClrType.IsAbstract);

            foreach (var x in entityTypes)
            {
                var entity = modelBuilder.Entity(x.ClrType);
                
                // Configure Id as primary key with gen_random_uuid() default value
                // Use a value converter to map string Id to UUID in database
                var converter = new ValueConverter<string?, Guid>(
                    v => string.IsNullOrEmpty(v) ? Guid.Empty : Guid.Parse(v),
                    v => v.ToString());

                var idProperty = entity.Property("Id")
                    .HasColumnType("uuid")
                    .HasDefaultValueSql("gen_random_uuid()")
                    .HasConversion(converter)
                    .IsRequired(false);
                
                // Ensure Guid.Empty is treated as "unset" so the DB generates a UUID
                idProperty.Metadata.SetBeforeSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
                
                entity.HasKey("Id");

                // Configure timestamps
                entity.Property("CreatedOn")
                    .HasColumnType("timestamp with time zone");
                
                entity.Property("UpdatedOn")
                    .HasColumnType("timestamp with time zone");
            }
        }

        // Override SaveChanges to ensure timestamps are set
        public override int SaveChanges()
        {
            UpdateTimestamps();
            return base.SaveChanges();
        }

        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            UpdateTimestamps();
            return await base.SaveChangesAsync(cancellationToken);
        }

        private void UpdateTimestamps()
        {
            var entries = ChangeTracker.Entries<Entity>();
            var now = DateTime.UtcNow;

            foreach (var entry in entries)
            {
                if (entry.State == EntityState.Added)
                {
                    entry.Entity.CreatedOn = now;
                    entry.Entity.UpdatedOn = now;
                }
                else if (entry.State == EntityState.Modified)
                {
                    entry.Entity.UpdatedOn = now;
                }
            }
        }
    }
}
