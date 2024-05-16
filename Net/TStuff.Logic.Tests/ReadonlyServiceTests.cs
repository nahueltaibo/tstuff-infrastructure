using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using System.Linq;
using TStuff.Data.Repositories.Abstractions;
using TStuff.Data.Sql.Repositories;
using TStuff.Logic.Services;
using TStuff.Model.Queries;

namespace TStuff.Logic.Tests
{
    [TestFixture]
    public class ReadonlyServiceTests
    {
        private DbContextOptions<TestDbContext> _options;

        [SetUp]
        public void Setup()
        {
            _options = new DbContextOptionsBuilder<TestDbContext>()
                .UseInMemoryDatabase(databaseName: "TestDatabase")
                .Options;

            // Clear all records from the database
            using (var context = new TestDbContext(_options))
            {
                context.Database.EnsureDeleted();
                context.Database.EnsureCreated(); // Recreate the database
            }
        }

        [Test]
        public async Task GetAll_With_No_SearchTerm_Nor_Filter_Returns_Everything()
        {
            // Arrange
            using (var context = new TestDbContext(_options))
            {
                context.Set<TestEntity>().Add(new TestEntity { Id = "1", Name = "Test Entity 1", Description = "Description 1" });
                context.Set<TestEntity>().Add(new TestEntity { Id = "2", Name = "Entity 2", Description = "Test Description" });
                context.Set<TestEntity>().Add(new TestEntity { Id = "3", Name = "Another Entity", Description = "Another Description" });
                await context.SaveChangesAsync();
            }

            using (var context = new TestDbContext(_options))
            {
                var repository = new ReadOnlySqlRepository<TestEntity>(context, new NullLogger<ReadOnlySqlRepository<TestEntity>>());
                var service = new ReadOnlyService<TestEntity>(repository);

                // Act
                var filteredEntities = await service.GetAllAsync();

                // Assert
                Assert.That(filteredEntities.Data.Count, Is.EqualTo(3));
            }
        }

        [Test]
        public async Task GetAll_With_SearchTerm_FiltersByQuickSearchableProperties()
        {
            // Arrange
            using (var context = new TestDbContext(_options))
            {
                context.Set<TestEntity>().Add(new TestEntity { Id = "1", Name = "Test Entity 1", Description = "Description 1" });
                context.Set<TestEntity>().Add(new TestEntity { Id = "2", Name = "Entity 2", Description = "Test Description" });
                context.Set<TestEntity>().Add(new TestEntity { Id = "3", Name = "Another Entity", Description = "Another Description" });
                await context.SaveChangesAsync();
            }

            using (var context = new TestDbContext(_options))
            {
                var repository = new ReadOnlySqlRepository<TestEntity>(context, new NullLogger<ReadOnlySqlRepository<TestEntity>>());
                var service = new ReadOnlyService<TestEntity>(repository);

                var requestParameters = new RequestParameters
                {
                    SearchTerm = "Test"
                };

                // Act
                var filteredEntities = await service.GetAllAsync(requestParameters);

                // Assert
                Assert.That(filteredEntities.Data.Count, Is.EqualTo(2));
                Assert.That(filteredEntities.Data.Any(e => e.Id == "1"));
                Assert.That(filteredEntities.Data.Any(e => e.Id == "2"));
            }
        }

        [Test]
        public async Task SearchByQuickFilter_IgnoresNonQuickSearchableProperties()
        {
            // Arrange
            using (var context = new TestDbContext(_options))
            {
                context.Set<TestEntity>().Add(new TestEntity { Id = "1", Name = "Test Entity 1", Description = "Description 1" });
                context.Set<TestEntity>().Add(new TestEntity { Id = "2", Name = "Entity 2", Description = "Test Description", NotQuickSearchable = "Test NotQuickSearchable" });
                context.Set<TestEntity>().Add(new TestEntity { Id = "3", Name = "Another Entity", Description = "Another Description" });
                await context.SaveChangesAsync();
            }

            using (var context = new TestDbContext(_options))
            {
                var repository = new ReadOnlySqlRepository<TestEntity>(context, new NullLogger<ReadOnlySqlRepository<TestEntity>>());
                var service = new ReadOnlyService<TestEntity>(repository);

                // Act
                var requestParameters = new RequestParameters
                {
                    SearchTerm = "NotQuickSearchable"
                };
                var filteredEntities = await service.GetAllAsync(requestParameters);

                // Assert
                Assert.That(filteredEntities.Data.Count, Is.EqualTo(0));
            }
        }
    }
}
