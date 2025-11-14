using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using TStuff.Persistance.Sql.Repositories;
using TStuff.Model.Queries;

namespace TStuff.Persistance.Sql.Tests
{
    [TestFixture]
    public class ReadOnlySqlRepositoryTests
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
        public async Task GetById_Returns_EntityIfExists()
        {
            // Arrange
            using (var context = new TestDbContext(_options))
            {
                context.Set<TestEntity>().Add(new TestEntity { Id = "1", Name = "Test Entity" });
                await context.SaveChangesAsync();
            }

            using (var context = new TestDbContext(_options))
            {
                var repository = new ReadOnlySqlRepository<TestEntity>(context, new NullLogger<ReadOnlySqlRepository<TestEntity>>());

                // Act
                var result = repository.GetById(1);

                // Assert
                Assert.NotNull(result);
                Assert.AreEqual("1", result.Id);
                Assert.AreEqual("Test Entity", result.Name);
            }
        }

        [Test]
        public void GetById_Returns_Null_IfEntityDoesNotExist()
        {
            // Arrange
            using (var context = new TestDbContext(_options))
            {
                // No entities added to the database
            }

            using (var context = new TestDbContext(_options))
            {
                var repository = new ReadOnlySqlRepository<TestEntity>(context, new NullLogger<ReadOnlySqlRepository<TestEntity>>());

                // Act
                var result = repository.GetById(1);

                // Assert
                Assert.Null(result);
            }
        }

        //[Test]
        //public async Task GetByIdsAsync_Returns_Entities_Belonging_To_Current_User()
        //{
        //    // Arrange
        //    var ids = new List<int> { 1, 2 };
        //    var entities = new List<TestEntity>
        //    {
        //        new TestEntity { Id = 1, Name = "First"},
        //        new TestEntity { Id = 2, Name = "Second" },
        //        new TestEntity { Id = 3, Name = "Third" } // Entity belonging to a different user
        //    };

        //    // Add entities to the database
        //    using (var context = new TestDbContext(_options))
        //    {
        //        await context.AddRangeAsync(entities);
        //        await context.SaveChangesAsync();
        //    }

        //    // Create the repository instance
        //    var repository = new ReadOnlySqlRepository<TestEntity>(new TestDbContext(_options), new NullLogger<ReadOnlySqlRepository<TestEntity>>());

        //    // Act
        //    var result = await repository.GetByIdsAsync(ids);

        //    // Assert
        //    Assert.IsNotNull(result);
        //    Assert.AreEqual(2, result.Count()); // Ensure only entities belonging to the current user are returned
        //    Assert.IsTrue(result.All(e => ids.Contains(e.Id))); // Ensure all returned entities have the correct IDs
        //}

        //[Test]
        //public async Task GetByIdAsync_Returns_EntityIfExists()
        //{
        //    // Arrange
        //    using (var context = new TestDbContext(_options))
        //    {
        //        context.Set<TestEntity>().Add(new TestEntity { Id = 1, Name = "Test Entity" });
        //        await context.SaveChangesAsync();
        //    }

        //    using (var context = new TestDbContext(_options))
        //    {
        //        var repository = new ReadOnlySqlRepository<TestEntity>(context, new NullLogger<ReadOnlySqlRepository<TestEntity>>());

        //        // Act
        //        var result = await repository.GetByIdAsync(1);

        //        // Assert
        //        Assert.NotNull(result);
        //        Assert.AreEqual(1, result.Id);
        //        Assert.AreEqual("Test Entity", result.Name);
        //    }
        //}

        //[Test]
        //public async Task GetByIdAsync_Returns_Null_IfEntityDoesNotExist()
        //{
        //    // Arrange
        //    using (var context = new TestDbContext(_options))
        //    {
        //        // No entities added to the database
        //    }

        //    using (var context = new TestDbContext(_options))
        //    {
        //        var repository = new ReadOnlySqlRepository<TestEntity>(context, new NullLogger<ReadOnlySqlRepository<TestEntity>>());

        //        // Act
        //        var result = await repository.GetByIdAsync(1);

        //        // Assert
        //        Assert.Null(result);
        //    }
        //}

        [Test]
        public async Task GetAll_Returns_AllRecords()
        {
            // Arrange: Add two records to the database
            using (var context = new TestDbContext(_options))
            {
                context.Set<TestEntity>().Add(new TestEntity { Id = "1", Name = "Test Entity 1" });
                context.Set<TestEntity>().Add(new TestEntity { Id = "2", Name = "Test Entity 2" });
                await context.SaveChangesAsync();
            }

            using (var context = new TestDbContext(_options))
            {
                var repository = new ReadOnlySqlRepository<TestEntity>(context, new NullLogger<ReadOnlySqlRepository<TestEntity>>());

                // Act: Call the GetAll method
                var allRecords = repository.GetAll().ToList(); // Convert to list to execute the query immediately

                // Assert: Verify that both records are returned
                Assert.AreEqual(2, allRecords.Count);
                Assert.IsTrue(allRecords.Any(e => e.Id == "1" && e.Name == "Test Entity 1"));
                Assert.IsTrue(allRecords.Any(e => e.Id == "2" && e.Name == "Test Entity 2"));
            }
        }

        //[Test]
        //public async Task GetAllAsync_Returns_Correct_PageSize()
        //{
        //    // Arrange: Add multiple records to the database
        //    using (var context = new TestDbContext(_options))
        //    {
        //        for (int i = 1; i <= 10; i++)
        //        {
        //            context.Set<TestEntity>().Add(new TestEntity { Id = i, Name = $"Test Entity {i}" });
        //        }
        //        await context.SaveChangesAsync();
        //    }

        //    using (var context = new TestDbContext(_options))
        //    {
        //        var repository = new ReadOnlySqlRepository<TestEntity>(context, new NullLogger<ReadOnlySqlRepository<TestEntity>>());

        //        // Act: Call the GetAllAsync method with page size 5
        //        var page = await repository.GetAllAsync(new RequestParams { PageSize = 5 });

        //        // Assert: Verify that the correct number of records are returned for the specified page size
        //        Assert.AreEqual(5, page.Data.Count());
        //    }
        //}

        //[Test]
        //public async Task GetAllAsync_Returns_Correct_PageNumber()
        //{
        //    // Arrange: Add multiple records to the database
        //    using (var context = new TestDbContext(_options))
        //    {
        //        for (int i = 1; i <= 10; i++)
        //        {
        //            context.Set<TestEntity>().Add(new TestEntity { Id = i, Name = $"Test Entity {i}" });
        //        }
        //        await context.SaveChangesAsync();
        //    }

        //    using (var context = new TestDbContext(_options))
        //    {
        //        var repository = new ReadOnlySqlRepository<TestEntity>(context, new NullLogger<ReadOnlySqlRepository<TestEntity>>());

        //        // Act: Call the GetAllAsync method with page size 5 and page number 2
        //        var page = await repository.GetAllAsync(new RequestParams { Page = 2, PageSize = 5 });

        //        // Assert: Verify that the correct records are returned for the specified page number
        //        Assert.AreEqual(5, page.Data.Count());
        //        Assert.AreEqual("Test Entity 6", page.Data.First().Name);
        //        Assert.AreEqual("Test Entity 10", page.Data.Last().Name);
        //    }
        //}

        //[Test]
        //public async Task GetAllAsync_Returns_Correct_Metadata()
        //{
        //    // Arrange: Add multiple records to the database
        //    using (var context = new TestDbContext(_options))
        //    {
        //        for (int i = 1; i <= 10; i++)
        //        {
        //            context.Set<TestEntity>().Add(new TestEntity { Id = i, Name = $"Test Entity {i}" });
        //        }
        //        await context.SaveChangesAsync();
        //    }

        //    using (var context = new TestDbContext(_options))
        //    {
        //        var repository = new ReadOnlySqlRepository<TestEntity>(context, new NullLogger<ReadOnlySqlRepository<TestEntity>>());

        //        // Act: Call the GetAllAsync method with page size 5 and page number 2
        //        var page = await repository.GetAllAsync(new RequestParams { Page = 2, PageSize = 5 });

        //        // Assert: Verify that the metadata is correct
        //        Assert.AreEqual(2, page.Metadata.Page);
        //        Assert.AreEqual(5, page.Metadata.PageSize);
        //        Assert.AreEqual(10, page.Metadata.TotalItems);
        //        Assert.AreEqual(2, page.Metadata.TotalPages);
        //    }
        //}

        //[Test]
        //public void GetAllAsync_Throws_NotSupportedException_When_Filtering_By_Nonexistent_Property()
        //{
        //    // Arrange
        //    using (var context = new TestDbContext(_options))
        //    {
        //        var repository = new ReadOnlySqlRepository<TestEntity>(context, new NullLogger<ReadOnlySqlRepository<TestEntity>>());

        //        // Act & Assert: Call GetAllAsync with filtering by a nonexistent property
        //        var nonExistentProperty = "NonexistentProperty";
        //        var filters = new List<Filter> { new Filter { Property = nonExistentProperty, Value = "someValue", Operation = "eq" } };
        //        var exception = Assert.ThrowsAsync<NotSupportedException>(async () => await repository.GetAllAsync(new RequestParams { Filter = filters }));

        //        // Assert: Verify that the exception message contains the invalid property name
        //        Assert.AreEqual($"Invalid property '{nonExistentProperty}' specified in filter.", exception.Message);
        //    }
        //}

        //[Test]
        //public async Task GetAllAsync_Filters_Eq_Entities_With_CaseInsensitive_Property_Name()
        //{
        //    // Arrange: Add entities to the database
        //    using (var context = new TestDbContext(_options))
        //    {
        //        context.Set<TestEntity>().Add(new TestEntity { Id = 1, Name = "Test Entity 1", Category = "A" });
        //        await context.SaveChangesAsync();
        //    }

        //    using (var context = new TestDbContext(_options))
        //    {
        //        var repository = new ReadOnlySqlRepository<TestEntity>(context, new NullLogger<ReadOnlySqlRepository<TestEntity>>());

        //        // Act: Call GetAllAsync with a filter for 'category' instead of 'Category'
        //        var filter = new List<Filter> { new Filter { Property = "category", Value = "A", Operation = "eq" } };
        //        var response = await repository.GetAllAsync(new RequestParams { Filter = filter });

        //        // Assert: Verify that the filter is applied correctly
        //        Assert.AreEqual(1, response.Data.Count());
        //        Assert.AreEqual("A", response.Data.First().Category);
        //    }
        //}

        //[Test]
        //public async Task GetAllAsync_Filters_Eq_Entities_With_CaseSensitive_Filter_Value()
        //{
        //    // Arrange: Add entities with different category cases to the database
        //    using (var context = new TestDbContext(_options))
        //    {
        //        context.Set<TestEntity>().Add(new TestEntity { Id = 1, Name = "Test Entity 1", Category = "A" });
        //        context.Set<TestEntity>().Add(new TestEntity { Id = 2, Name = "Test Entity 2", Category = "b" });
        //        context.Set<TestEntity>().Add(new TestEntity { Id = 3, Name = "Test Entity 3", Category = "C" });
        //        await context.SaveChangesAsync();
        //    }

        //    using (var context = new TestDbContext(_options))
        //    {
        //        var repository = new ReadOnlySqlRepository<TestEntity>(context, new NullLogger<ReadOnlySqlRepository<TestEntity>>());

        //        // Act: Call GetAllAsync with a filter for 'a' instead of 'A'
        //        var filter = new List<Filter> { new Filter { Property = "Category", Value = "a", Operation = "eq" } };
        //        var response = await repository.GetAllAsync(new RequestParams { Filter = filter });

        //        // Assert: Verify that the filter is applied correctly
        //        Assert.AreEqual(1, response.Data.Count());
        //        Assert.AreEqual("A", response.Data.First().Category);
        //    }
        //}

        //[Test]
        //public async Task GetAllAsync_Filters_Neq_Entities_With_CaseInsensitive_Property_Name()
        //{
        //    // Arrange: Add entities to the database
        //    using (var context = new TestDbContext(_options))
        //    {
        //        context.Set<TestEntity>().Add(new TestEntity { Id = 1, Name = "Test Entity 1", Category = "A" });
        //        await context.SaveChangesAsync();
        //    }

        //    using (var context = new TestDbContext(_options))
        //    {
        //        var repository = new ReadOnlySqlRepository<TestEntity>(context, new NullLogger<ReadOnlySqlRepository<TestEntity>>());

        //        // Act: Call GetAllAsync with a filter for 'category' instead of 'Category'
        //        var filter = new List<Filter> { new Filter { Property = "category", Value = "A", Operation = "neq" } };
        //        var response = await repository.GetAllAsync(new RequestParams { Filter = filter });

        //        // Assert: Verify that the filter is applied correctly
        //        Assert.AreEqual(0, response.Data.Count());
        //    }
        //}

        //[Test]
        //public async Task GetAllAsync_Filters_Neq_Entities_With_CaseSensitive_Filter_Value()
        //{
        //    // Arrange: Add entities with different category cases to the database
        //    using (var context = new TestDbContext(_options))
        //    {
        //        context.Set<TestEntity>().Add(new TestEntity { Id = 1, Name = "Test Entity 1", Category = "A" });
        //        context.Set<TestEntity>().Add(new TestEntity { Id = 2, Name = "Test Entity 2", Category = "b" });
        //        context.Set<TestEntity>().Add(new TestEntity { Id = 3, Name = "Test Entity 3", Category = "C" });
        //        await context.SaveChangesAsync();
        //    }

        //    using (var context = new TestDbContext(_options))
        //    {
        //        var repository = new ReadOnlySqlRepository<TestEntity>(context, new NullLogger<ReadOnlySqlRepository<TestEntity>>());

        //        // Act: Call GetAllAsync with a filter for 'a' instead of 'A'
        //        var filter = new List<Filter> { new Filter { Property = "Category", Value = "a", Operation = "neq" } };
        //        var response = await repository.GetAllAsync(new RequestParams { Filter = filter });

        //        // Assert: Verify that the filter is applied correctly
        //        Assert.AreEqual(2, response.Data.Count());
        //        Assert.IsFalse(response.Data.Any(e => e.Category == "A"));
        //    }
        //}

        //[Test]
        //public async Task GetAllAsync_Filters_Contains_Entities_With_CaseInsensitive_Property_Name()
        //{
        //    // Arrange: Add entities to the database
        //    using (var context = new TestDbContext(_options))
        //    {
        //        context.Set<TestEntity>().Add(new TestEntity { Id = 1, Name = "Test Entity 1", Category = "Apple" });
        //        await context.SaveChangesAsync();
        //    }

        //    using (var context = new TestDbContext(_options))
        //    {
        //        var repository = new ReadOnlySqlRepository<TestEntity>(context, new NullLogger<ReadOnlySqlRepository<TestEntity>>());

        //        // Act: Call GetAllAsync with a filter for 'category' instead of 'Category'
        //        var filter = new List<Filter> { new Filter { Property = "category", Value = "Appl", Operation = "contains" } };
        //        var response = await repository.GetAllAsync(new RequestParams { Filter = filter });

        //        // Assert: Verify that the filter is applied correctly
        //        Assert.AreEqual(1, response.Data.Count());
        //        Assert.AreEqual("Apple", response.Data.First().Category);
        //    }
        //}

        //[Test]
        //public async Task GetAllAsync_Filters_Contains_Entities_With_CaseInsensitive_Filter_Value()
        //{
        //    // Arrange: Add entities with different category cases to the database
        //    using (var context = new TestDbContext(_options))
        //    {
        //        context.Set<TestEntity>().Add(new TestEntity { Id = 1, Name = "Test Entity 1", Category = "Apple" });
        //        context.Set<TestEntity>().Add(new TestEntity { Id = 2, Name = "Test Entity 2", Category = "Banana" });
        //        context.Set<TestEntity>().Add(new TestEntity { Id = 3, Name = "Test Entity 3", Category = "Orange" });
        //        await context.SaveChangesAsync();
        //    }

        //    using (var context = new TestDbContext(_options))
        //    {
        //        var repository = new ReadOnlySqlRepository<TestEntity>(context, new NullLogger<ReadOnlySqlRepository<TestEntity>>());

        //        // Act: Call GetAllAsync with a filter for 'appl' instead of 'Apple'
        //        var filter = new List<Filter> { new Filter { Property = "Category", Value = "appl", Operation = "contains" } };
        //        var response = await repository.GetAllAsync(new RequestParams { Filter = filter });

        //        // Assert: Verify that the filter is applied correctly
        //        Assert.AreEqual(1, response.Data.Count());
        //        Assert.AreEqual("Apple", response.Data.First().Category);
        //    }
        //}

        //[Test]
        //public async Task GetAllAsync_Filters_Contains_Entities_With_Multiple_Words()
        //{
        //    // Arrange: Add entities to the database
        //    using (var context = new TestDbContext(_options))
        //    {
        //        context.Set<TestEntity>().Add(new TestEntity { Id = 1, Name = "Apple Banana Orange", Category = "Fruit" });
        //        context.Set<TestEntity>().Add(new TestEntity { Id = 2, Name = "Banana Orange Apple", Category = "Fruit" });
        //        context.Set<TestEntity>().Add(new TestEntity { Id = 3, Name = "Plum Apple Banana", Category = "Fruit" });
        //        await context.SaveChangesAsync();
        //    }

        //    using (var context = new TestDbContext(_options))
        //    {
        //        var repository = new ReadOnlySqlRepository<TestEntity>(context, new NullLogger<ReadOnlySqlRepository<TestEntity>>());

        //        // Act: Call GetAllAsync with a filter containing multiple words
        //        var filter = new List<Filter> { new Filter { Property = "Name", Value = "Banana Orange", Operation = "contains" } };
        //        var response = await repository.GetAllAsync(new RequestParams { Filter = filter });

        //        // Assert: Verify that the filter is applied correctly
        //        Assert.AreEqual(2, response.Data.Count());
        //        Assert.IsTrue(response.Data.All(e => e.Name.Contains("Banana") && e.Name.Contains("Orange")));
        //    }
        //}

        //[Test]
        //public async Task GetAllAsync_Filters_Contains_Entities_With_Multiple_Numbers()
        //{
        //    // Arrange: Add entities with different IDs to the database
        //    using (var context = new TestDbContext(_options))
        //    {
        //        context.Set<TestEntity>().Add(new TestEntity { Id = 1, Name = "Test Entity 1", Category = "Apple" });
        //        context.Set<TestEntity>().Add(new TestEntity { Id = 2, Name = "Test Entity 2", Category = "Banana" });
        //        context.Set<TestEntity>().Add(new TestEntity { Id = 3, Name = "Test Entity 3", Category = "Orange" });
        //        await context.SaveChangesAsync();
        //    }

        //    using (var context = new TestDbContext(_options))
        //    {
        //        var repository = new ReadOnlySqlRepository<TestEntity>(context, new NullLogger<ReadOnlySqlRepository<TestEntity>>());

        //        // Act: Call GetAllAsync with a filter for IDs contained in a list
        //        var filter = new List<Filter> { new Filter { Property = "Id", Value = "2,3", Operation = "contains" } };
        //        var response = await repository.GetAllAsync(new RequestParams { Filter = filter });

        //        // Assert: Verify that the filter is applied correctly
        //        Assert.AreEqual(2, response.Data.Count());
        //        Assert.IsTrue(response.Data.Any(e => e.Id == 2));
        //        Assert.IsTrue(response.Data.Any(e => e.Id == 3));
        //    }
        //}

        //[Test]
        //public async Task GetAllAsync_Sorts_Entities_By_Property_In_Ascending_Order()
        //{
        //    // Arrange: Add entities with different category cases to the database
        //    using (var context = new TestDbContext(_options))
        //    {
        //        context.Set<TestEntity>().Add(new TestEntity { Id = 1, Name = "Entity 1", Category = "B" });
        //        context.Set<TestEntity>().Add(new TestEntity { Id = 2, Name = "Entity 2", Category = "A" });
        //        await context.SaveChangesAsync();
        //    }

        //    using (var context = new TestDbContext(_options))
        //    {
        //        var repository = new ReadOnlySqlRepository<TestEntity>(context, new NullLogger<ReadOnlySqlRepository<TestEntity>>());

        //        // Act: Call GetAllAsync with sorting by 'Category' in ascending order
        //        var sort = new List<Sort> { new Sort { Property = "Category", Order = "asc" } };
        //        var response = await repository.GetAllAsync(new RequestParams { Sort = sort });

        //        // Assert: Verify that the entities are sorted correctly
        //        Assert.AreEqual(2, response.Data.Count());
        //        Assert.AreEqual("A", response.Data.First().Category);
        //        Assert.AreEqual("B", response.Data.Last().Category);
        //    }
        //}

        //    [Test]
        //    public async Task GetAllAsync_Sorts_Entities_By_Property_In_Descending_Order()
        //    {
        //        // Arrange: Add entities with different category cases to the database
        //        using (var context = new TestDbContext(_options))
        //        {
        //            context.Set<TestEntity>().Add(new TestEntity { Id = 1, Name = "Entity 1", Category = "A" });
        //            context.Set<TestEntity>().Add(new TestEntity { Id = 2, Name = "Entity 2", Category = "B" });
        //            await context.SaveChangesAsync();
        //        }

        //        using (var context = new TestDbContext(_options))
        //        {
        //            var repository = new ReadOnlySqlRepository<TestEntity>(context, new NullLogger<ReadOnlySqlRepository<TestEntity>>());

        //            // Act: Call GetAllAsync with sorting by 'Category' in ascending order
        //            var sort = new List<Sort> { new Sort { Property = "Category", Order = "desc" } };
        //            var response = await repository.GetAllAsync(new RequestParams { Sort = sort });

        //            // Assert: Verify that the entities are sorted correctly
        //            Assert.AreEqual(2, response.Data.Count());
        //            Assert.AreEqual("B", response.Data.First().Category);
        //            Assert.AreEqual("A", response.Data.Last().Category);
        //        }
        //    }

        //    [Test]
        //    public void GetAllAsync_Throws_NotSupportedException_When_Sorting_By_Nonexistent_Property()
        //    {
        //        using (var context = new TestDbContext(_options))
        //        {
        //            var repository = new ReadOnlySqlRepository<TestEntity>(context, new NullLogger<ReadOnlySqlRepository<TestEntity>>());

        //            // Arrange
        //            var invalidPropertyName = "NonexistentProperty";
        //            var sort = new List<Sort> { new Sort { Property = invalidPropertyName, Order = "asc" } };

        //            // Act & Assert
        //            var exception = Assert.ThrowsAsync<NotSupportedException>(async () => await repository.GetAllAsync(new RequestParams { Sort = sort }));
        //            Assert.AreEqual($"Invalid sort property '{invalidPropertyName}'.", exception.Message);
        //        }
        //    }

        //    [Test]
        //    public void GetAllAsync_Throws_NotSupportedException_When_Invalid_Sorting_Order()
        //    {
        //        using (var context = new TestDbContext(_options))
        //        {
        //            var repository = new ReadOnlySqlRepository<TestEntity>(context, new NullLogger<ReadOnlySqlRepository<TestEntity>>());

        //            // Arrange
        //            var invalidSortOrder = "invalid";
        //            var sort = new List<Sort> { new Sort { Property = "Category", Order = invalidSortOrder } };

        //            // Act & Assert
        //            var exception = Assert.ThrowsAsync<NotSupportedException>(async () => await repository.GetAllAsync(new RequestParams { Sort = sort }));
        //            Assert.AreEqual($"Invalid sort order '{invalidSortOrder}'.", exception.Message);
        //        }
        //    }

        //    [Test]
        //    public async Task GetAllAsync_Sorts_Entities_Case_Insensitive()
        //    {
        //        // Arrange: Add entities with different category cases to the database
        //        using (var context = new TestDbContext(_options))
        //        {
        //            context.Set<TestEntity>().Add(new TestEntity { Id = 1, Name = "Entity 1", Category = "B" });
        //            context.Set<TestEntity>().Add(new TestEntity { Id = 2, Name = "Entity 2", Category = "A" });
        //            await context.SaveChangesAsync();
        //        }

        //        using (var context = new TestDbContext(_options))
        //        {
        //            var repository = new ReadOnlySqlRepository<TestEntity>(context, new NullLogger<ReadOnlySqlRepository<TestEntity>>());

        //            // Act: Call GetAllAsync with sorting by 'category' (case-insensitive)
        //            var sort = new List<Sort> { new Sort { Property = "CATEGORY", Order = "asc" } };
        //            var response = await repository.GetAllAsync(new RequestParams { Sort = sort });

        //            // Assert: Verify that the entities are sorted correctly
        //            Assert.AreEqual(2, response.Data.Count());
        //            Assert.AreEqual("A", response.Data.First().Category);
        //            Assert.AreEqual("B", response.Data.Last().Category);
        //        }
        //    }

        //    [Test]
        //    public async Task GetAllAsync_Sorts_Entities_By_Two_Properties()
        //    {
        //        // Arrange: Add entities with different category cases to the database
        //        using (var context = new TestDbContext(_options))
        //        {
        //            context.Set<TestEntity>().Add(new TestEntity { Id = 1, Name = "Entity 1", Category = "C" });
        //            context.Set<TestEntity>().Add(new TestEntity { Id = 2, Name = "Entity 2", Category = "A" });
        //            context.Set<TestEntity>().Add(new TestEntity { Id = 3, Name = "Entity 3", Category = "B" });
        //            context.Set<TestEntity>().Add(new TestEntity { Id = 4, Name = "Entity 4", Category = "C" });
        //            await context.SaveChangesAsync();
        //        }

        //        using (var context = new TestDbContext(_options))
        //        {
        //            var repository = new ReadOnlySqlRepository<TestEntity>(context, new NullLogger<ReadOnlySqlRepository<TestEntity>>());

        //            // Act: Call GetAllAsync with sorting by 'Category' in ascending order and 'Name' in descending order
        //            var sorts = new List<Sort>
        //            {
        //                new Sort { Property = "Category", Order = "asc" },
        //                new Sort { Property = "Name", Order = "desc" }
        //            };
        //            var response = await repository.GetAllAsync(new RequestParams { Sort = sorts });

        //            // Assert: Verify that the entities are sorted correctly
        //            Assert.AreEqual(4, response.Data.Count());
        //            var resultList = response.Data.ToList();
        //            Assert.AreEqual("A", resultList[0].Category);
        //            Assert.AreEqual("B", resultList[1].Category);
        //            Assert.AreEqual("Entity 4", resultList[2].Name);
        //            Assert.AreEqual("Entity 1", resultList[3].Name);
        //        }
        //    }
    }
}