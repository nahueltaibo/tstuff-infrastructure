using Microsoft.EntityFrameworkCore;
using System.Linq;

namespace TStuff.Logic.Tests
{
    [TestFixture]
    public class BaseReadonlyServiceTests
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
        public async Task SearchByQuickFilter_FiltersByQuickSearchableProperties()
        {
            // Arrange
            using (var context = new TestDbContext(_options))
            {
                context.Set<TestEntity>().Add(new TestEntity { Id = 1, Name = "Test Entity 1", Description = "Description 1" });
                context.Set<TestEntity>().Add(new TestEntity { Id = 2, Name = "Entity 2", Description = "Test Description" });
                context.Set<TestEntity>().Add(new TestEntity { Id = 3, Name = "Another Entity", Description = "Another Description" });
                await context.SaveChangesAsync();
            }

            using (var context = new TestDbContext(_options))
            {
                var service = new TestEntityReadOnlyService();

                // Act
                var filteredEntities = service.SearchByQuickFilter(context.Set<TestEntity>(), "Test");

                // Assert
                var filteredList = filteredEntities.ToList();
                Assert.That(filteredList.Count, Is.EqualTo(2));
                Assert.That(filteredList.Any(e => e.Id == 1));
                Assert.That(filteredList.Any(e => e.Id == 2));
            }
        }

        [Test]
        public async Task SearchByQuickFilter_IgnoresNonQuickSearchableProperties()
        {
            // Arrange
            using (var context = new TestDbContext(_options))
            {
                context.Set<TestEntity>().Add(new TestEntity { Id = 1, Name = "Test Entity 1", Description = "Description 1" });
                context.Set<TestEntity>().Add(new TestEntity { Id = 2, Name = "Entity 2", Description = "Test Description", NotQuickSearchable = "Test NotQuickSearchable" });
                context.Set<TestEntity>().Add(new TestEntity { Id = 3, Name = "Another Entity", Description = "Another Description" });
                await context.SaveChangesAsync();
            }

            using (var context = new TestDbContext(_options))
            {
                var service = new TestEntityReadOnlyService();

                // Act
                var filteredEntities = service.SearchByQuickFilter(context.Set<TestEntity>(), "NotQuickSearchable");

                // Assert
                var filteredList = filteredEntities.ToList();
                Assert.That(filteredList.Count, Is.EqualTo(0));
            }
        }
    }
}
