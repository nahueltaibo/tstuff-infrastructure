using Microsoft.EntityFrameworkCore;

namespace TStuff.Infrastructure.Data.Postgres.Tests
{
    /// <summary>
    /// Base class for integration tests demonstrating proper usage of TStuff Postgres library.
    /// This shows how consumers should set up their DbContext and apply migrations.
    /// </summary>
    public class PostgresDbIntegrationTests
    {
        public const string ConnectionString = "Host=localhost;Port=5432;Database=tstuff_integration_tests;Username=postgres;Password=postgres";
        private static bool _initialized = false;
        private static readonly object _lock = new object();

        public PostgresDbIntegrationTests()
        {
            InitializeDatabase();
            CleanupTestData();
        }

        private static void InitializeDatabase()
        {
            lock (_lock)
            {
                if (_initialized) return;

                // Apply migrations - this is what consumers should do
                using var context = CreateDbContextInternal();
                context.Database.Migrate();

                _initialized = true;
            }
        }

        private static TestDbContext CreateDbContextInternal()
        {
            var optionsBuilder = new DbContextOptionsBuilder<TestDbContext>();
            optionsBuilder.UseNpgsql(ConnectionString);
            
            return new TestDbContext(optionsBuilder.Options);
        }

        protected void CleanupTestData()
        {
            using var context = CreateDbContext();
            context.TestEntities.RemoveRange(context.TestEntities);
            context.SaveChanges();
        }

        protected TestDbContext CreateDbContext()
        {
            return CreateDbContextInternal();
        }
    }
}
