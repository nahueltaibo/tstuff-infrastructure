using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TStuff.Infrastructure.Data.Postgres.Tests
{
    /// <summary>
    /// Design-time factory for EF Core migrations.
    /// This allows `dotnet ef migrations` commands to work properly.
    /// </summary>
    public class TestDbContextFactory : IDesignTimeDbContextFactory<TestDbContext>
    {
        public TestDbContext CreateDbContext(string[] args)
        {
            var optionsBuilder = new DbContextOptionsBuilder<TestDbContext>();
            
            // Use the same connection string as the integration tests
            optionsBuilder.UseNpgsql(PostgresDbIntegrationTests.ConnectionString);
            
            return new TestDbContext(optionsBuilder.Options);
        }
    }
}
