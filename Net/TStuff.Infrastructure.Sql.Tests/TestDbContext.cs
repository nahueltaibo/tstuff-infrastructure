using Microsoft.EntityFrameworkCore;

namespace TStuff.Persistance.Sql.Tests
{
    internal class TestDbContext : DbContext
    {
        public TestDbContext(DbContextOptions<TestDbContext> options) : base(options)
        {
        }

        public DbSet<TestEntity> TestEntities { get; set; }

        public DbSet<TestUserEntity> TestUserEntities { get; set; }
    }
}
