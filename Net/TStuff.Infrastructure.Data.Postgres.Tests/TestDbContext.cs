using Microsoft.EntityFrameworkCore;
using TStuff.Infrastructure.Data.Postgres.Configuration;

namespace TStuff.Infrastructure.Data.Postgres.Tests
{
    /// <summary>
    /// Test DbContext demonstrating how to extend TStuffDbContext.
    /// Consumers should create their own DbContext similar to this.
    /// </summary>
    public class TestDbContext : TStuffDbContext
    {
        public TestDbContext(DbContextOptions<TestDbContext> options) : base(options)
        {
        }

        // Register your entities as DbSets
        public DbSet<TestEntity> TestEntities => Set<TestEntity>();
        
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            
            // Apply any additional custom configuration here
            // Base configuration handles Id, timestamps, and snake_case naming
        }
    }
}
