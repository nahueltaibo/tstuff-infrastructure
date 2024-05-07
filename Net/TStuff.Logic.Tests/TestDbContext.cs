using Microsoft.EntityFrameworkCore;

namespace TStuff.Logic.Tests
{
    internal class TestDbContext : DbContext
    {
        public TestDbContext(DbContextOptions options) : base(options)
        {
        }

        public DbSet<TestEntity> TestEntities { get; set; }

    }
}
