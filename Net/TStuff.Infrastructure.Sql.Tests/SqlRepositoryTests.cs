using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using TStuff.Persistance.Sql.Repositories;

namespace TStuff.Persistance.Sql.Tests
{
    [TestFixture]
    internal class SqlRepositoryTests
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
        public void Add_AddsEntityToDatabase()
        {
            // Arrange: Create an instance of the entity to be added
            var entityToAdd = new TestEntity { Id = 1, Name = "Test Entity 1" };

            // Act: Add the entity to the database
            using (var context = new TestDbContext(_options))
            {
                var repository = new SqlRepository<TestEntity>(context, new NullLogger<SqlRepository<TestEntity>>());

                repository.Add(entityToAdd);
            }

            // Assert: Retrieve the entity from the database and verify it matches the added entity
            using (var context = new TestDbContext(_options))
            {
                var repository = new SqlRepository<TestEntity>(context, new NullLogger<SqlRepository<TestEntity>>());

                var addedEntity = repository.GetById(1);

                Assert.NotNull(addedEntity);
                Assert.AreEqual("1", addedEntity.Id);
                Assert.AreEqual("Test Entity 1", addedEntity.Name);
            }
        }

        [Test]
        public void Add_DuplicateId_ThrowsException()
        {
            // Arrange: Add an entity with a specific ID to the database
            using (var context = new TestDbContext(_options))
            {
                var repository = new SqlRepository<TestEntity>(context, new NullLogger<SqlRepository<TestEntity>>());

                repository.Add(new TestEntity { Id = "1", Name = "Test Entity 1" });
            }

            // Act & Assert: Attempt to add another entity with the same ID and verify that an exception is thrown
            using (var context = new TestDbContext(_options))
            {
                var repository = new SqlRepository<TestEntity>(context, new NullLogger<SqlRepository<TestEntity>>());

                // Attempt to add an entity with the same ID
                Assert.Throws<ArgumentException>(() =>
                {
                    repository.Add(new TestEntity { Id = "1", Name = "Test Entity 2" });
                });
            }
        }

        [Test]
        public async Task AddAsync_AddsEntityToDatabase()
        {
            // Arrange: Create an instance of the entity to be added
            var entityToAdd = new TestEntity { Id = "1", Name = "Test Entity 1" };

            // Act: Add the entity to the database
            using (var context = new TestDbContext(_options))
            {
                var repository = new SqlRepository<TestEntity>(context, new NullLogger<SqlRepository<TestEntity>>());

                await repository.AddAsync(entityToAdd);
            }

            // Assert: Retrieve the entity from the database and verify it matches the added entity
            using (var context = new TestDbContext(_options))
            {
                var repository = new SqlRepository<TestEntity>(context, new NullLogger<SqlRepository<TestEntity>>());

                var addedEntity = repository.GetById(1);

                Assert.NotNull(addedEntity);
                Assert.AreEqual(1, addedEntity.Id);
                Assert.AreEqual("Test Entity 1", addedEntity.Name);
            }
        }

        [Test]
        public async Task AddAsync_DuplicateId_ThrowsException()
        {
            // Arrange: Add an entity with a specific ID to the database
            using (var context = new TestDbContext(_options))
            {
                var repository = new SqlRepository<TestEntity>(context, new NullLogger<SqlRepository<TestEntity>>());

                repository.Add(new TestEntity { Id = 1, Name = "Test Entity 1" });
            }

            // Act & Assert: Attempt to add another entity with the same ID and verify that an exception is thrown
            using (var context = new TestDbContext(_options))
            {
                var repository = new SqlRepository<TestEntity>(context, new NullLogger<SqlRepository<TestEntity>>());

                // Attempt to add an entity with the same ID
                Assert.ThrowsAsync<ArgumentException>(async () =>
                {
                    await repository.AddAsync(new TestEntity { Id = 1, Name = "Test Entity 2" });
                });
            }
        }

        [Test]
        public void AddRange_AddsMultipleEntitiesToDatabase()
        {
            // Arrange: Create a list of entities to be added
            var entitiesToAdd = new List<TestEntity>
    {
        new TestEntity { Id = 1, Name = "Test Entity 1" },
        new TestEntity { Id = 2, Name = "Test Entity 2" }
    };

            // Act: Add the entities to the database
            using (var context = new TestDbContext(_options))
            {
                var repository = new SqlRepository<TestEntity>(context, new NullLogger<SqlRepository<TestEntity>>());

                repository.AddRange(entitiesToAdd);
            }

            // Assert: Retrieve the entities from the database and verify that all are added
            using (var context = new TestDbContext(_options))
            {
                var repository = new SqlRepository<TestEntity>(context, new NullLogger<SqlRepository<TestEntity>>());

                var addedEntities = repository.GetAll().ToList();

                Assert.AreEqual(2, addedEntities.Count);
                Assert.IsTrue(addedEntities.Any(e => e.Id == "1" && e.Name == "Test Entity 1"));
                Assert.IsTrue(addedEntities.Any(e => e.Id == "2" && e.Name == "Test Entity 2"));
            }
        }

        [Test]
        public async Task AddRangeAsync_AddsMultipleEntitiesToDatabase()
        {
            // Arrange: Create a list of entities to be added
            var entitiesToAdd = new List<TestEntity>
    {
        new TestEntity { Id = 1, Name = "Test Entity 1" },
        new TestEntity { Id = 2, Name = "Test Entity 2" }
    };

            // Act: Add the entities to the database
            using (var context = new TestDbContext(_options))
            {
                var repository = new SqlRepository<TestEntity>(context, new NullLogger<SqlRepository<TestEntity>>());

                await repository.AddRangeAsync(entitiesToAdd);
            }

            // Assert: Retrieve the entities from the database and verify that all are added
            using (var context = new TestDbContext(_options))
            {
                var repository = new SqlRepository<TestEntity>(context, new NullLogger<SqlRepository<TestEntity>>());

                var addedEntities = repository.GetAll().ToList();

                Assert.AreEqual(2, addedEntities.Count);
                Assert.IsTrue(addedEntities.Any(e => e.Id == 1 && e.Name == "Test Entity 1"));
                Assert.IsTrue(addedEntities.Any(e => e.Id == 2 && e.Name == "Test Entity 2"));
            }
        }

        [Test]
        public void AddRange_DoesNotSaveEmptyList()
        {
            // Arrange: Create an empty list of entities
            var entitiesToAdd = new List<TestEntity>();

            // Act: Add the empty list to the database
            using (var context = new TestDbContext(_options))
            {
                var repository = new SqlRepository<TestEntity>(context, new NullLogger<SqlRepository<TestEntity>>());

                repository.AddRange(entitiesToAdd);
            }

            // Assert: Verify that no entities are added to the database
            using (var context = new TestDbContext(_options))
            {
                var repository = new SqlRepository<TestEntity>(context, new NullLogger<SqlRepository<TestEntity>>());

                var addedEntities = repository.GetAll().ToList();

                Assert.IsEmpty(addedEntities);
            }
        }

        [Test]
        public async Task AddRangeAsync_DoesNotSaveEmptyList()
        {
            // Arrange: Create an empty list of entities
            var entitiesToAdd = new List<TestEntity>();

            // Act: Add the empty list to the database
            using (var context = new TestDbContext(_options))
            {
                var repository = new SqlRepository<TestEntity>(context, new NullLogger<SqlRepository<TestEntity>>());

                await repository.AddRangeAsync(entitiesToAdd);
            }

            // Assert: Verify that no entities are added to the database
            using (var context = new TestDbContext(_options))
            {
                var repository = new SqlRepository<TestEntity>(context, new NullLogger<SqlRepository<TestEntity>>());

                var addedEntities = repository.GetAll().ToList();

                Assert.IsEmpty(addedEntities);
            }
        }

        [Test]
        public void AddRange_FailsIfAnyEntityExistsWithSameId()
        {
            // Arrange: Add an entity with a specific ID to the database
            using (var context = new TestDbContext(_options))
            {
                var repository = new SqlRepository<TestEntity>(context, new NullLogger<SqlRepository<TestEntity>>());

                repository.Add(new TestEntity { Id = 1, Name = "Test Entity 1" });
                context.SaveChanges();
            }

            // Act & Assert: Attempt to add a list of entities with the same ID and verify that an exception is thrown
            using (var context = new TestDbContext(_options))
            {
                var repository = new SqlRepository<TestEntity>(context, new NullLogger<SqlRepository<TestEntity>>());

                var entitiesToAdd = new List<TestEntity>
                {
                    new TestEntity { Id = 1, Name = "Test Entity 2" }
                };

                Assert.Throws<ArgumentException>(() =>
                {
                    repository.AddRange(entitiesToAdd);
                });
            }
        }

        [Test]
        public async Task AddRangeAsync_FailsIfAnyEntityExistsWithSameId()
        {
            // Arrange: Add an entity with a specific ID to the database
            using (var context = new TestDbContext(_options))
            {
                var repository = new SqlRepository<TestEntity>(context, new NullLogger<SqlRepository<TestEntity>>());

                repository.Add(new TestEntity { Id = 1, Name = "Test Entity 1" });
                await context.SaveChangesAsync();
            }

            // Act & Assert: Attempt to add a list of entities with the same ID and verify that an exception is thrown
            using (var context = new TestDbContext(_options))
            {
                var repository = new SqlRepository<TestEntity>(context, new NullLogger<SqlRepository<TestEntity>>());

                var entitiesToAdd = new List<TestEntity>
                {
                    new TestEntity { Id = 1, Name = "Test Entity 2" }
                };

                Assert.ThrowsAsync<ArgumentException>(async () =>
                {
                    await repository.AddRangeAsync(entitiesToAdd);
                });
            }
        }

        [Test]
        public void Update_ChangesPropertyOfModelForRequestedEntity()
        {
            // Arrange: Add two entities to the database
            using (var context = new TestDbContext(_options))
            {
                context.Set<TestEntity>().Add(new TestEntity { Id = 1, Name = "Test Entity 1" });
                context.Set<TestEntity>().Add(new TestEntity { Id = 2, Name = "Test Entity 2" });
                context.SaveChanges();
            }

            // Act: Update a property of the first entity
            using (var context = new TestDbContext(_options))
            {
                var repository = new SqlRepository<TestEntity>(context, new NullLogger<SqlRepository<TestEntity>>());

                var entityToUpdate = new TestEntity { Id = 1, Name = "Updated Name" };
                repository.Update(entityToUpdate);
            }

            // Assert: Verify that only the requested entity is updated
            using (var context = new TestDbContext(_options))
            {
                var updatedEntity = context.Set<TestEntity>().Find(1);
                var otherEntity = context.Set<TestEntity>().Find(2);

                Assert.NotNull(updatedEntity);
                Assert.AreEqual("Updated Name", updatedEntity.Name);
                Assert.AreEqual("Test Entity 2", otherEntity.Name); // Ensure other entity is not updated
            }
        }

        [Test]
        public async Task UpdateAsync_ChangesPropertyOfModelForRequestedEntity()
        {
            // Arrange: Add two entities to the database
            using (var context = new TestDbContext(_options))
            {
                context.Set<TestEntity>().Add(new TestEntity { Id = 1, Name = "Test Entity 1" });
                context.Set<TestEntity>().Add(new TestEntity { Id = 2, Name = "Test Entity 2" });
                await context.SaveChangesAsync();
            }

            // Act: Update a property of the first entity
            using (var context = new TestDbContext(_options))
            {
                var repository = new SqlRepository<TestEntity>(context, new NullLogger<SqlRepository<TestEntity>>());

                var entityToUpdate = new TestEntity { Id = 1, Name = "Updated Name" };
                await repository.UpdateAsync(entityToUpdate);
            }

            // Assert: Verify that only the requested entity is updated
            using (var context = new TestDbContext(_options))
            {
                var updatedEntity = await context.Set<TestEntity>().FindAsync(1);
                var otherEntity = await context.Set<TestEntity>().FindAsync(2);

                Assert.NotNull(updatedEntity);
                Assert.AreEqual("Updated Name", updatedEntity.Name);
                Assert.AreEqual("Test Entity 2", otherEntity.Name); // Ensure other entity is not updated
            }
        }

        [Test]
        public void Update_FailsIfEntityWithRequestedIdDoesNotExist()
        {
            // Arrange: No entities added to the database

            // Act & Assert: Attempt to update an entity with a non-existing ID and verify that an exception is thrown
            using (var context = new TestDbContext(_options))
            {
                var repository = new SqlRepository<TestEntity>(context, new NullLogger<SqlRepository<TestEntity>>());

                var entityToUpdate = new TestEntity { Id = 1, Name = "Updated Name" };

                Assert.Throws<DbUpdateConcurrencyException>(() =>
                {
                    repository.Update(entityToUpdate);
                });
            }
        }

        [Test]
        public void UpdateAsync_FailsIfEntityWithRequestedIdDoesNotExist()
        {
            // Arrange: No entities added to the database

            // Act & Assert: Attempt to update an entity with a non-existing ID and verify that an exception is thrown
            using (var context = new TestDbContext(_options))
            {
                var repository = new SqlRepository<TestEntity>(context, new NullLogger<SqlRepository<TestEntity>>());

                var entityToUpdate = new TestEntity { Id = 1, Name = "Updated Name" };

                Assert.ThrowsAsync<DbUpdateConcurrencyException>(async () =>
                {
                    await repository.UpdateAsync(entityToUpdate);
                });
            }
        }

        [Test]
        public void UpdateRange_ChangesPropertiesOfModelsForRequestedEntities()
        {
            // Arrange: Add two entities to the database
            using (var context = new TestDbContext(_options))
            {
                context.Set<TestEntity>().Add(new TestEntity { Id = 1, Name = "Test Entity 1" });
                context.Set<TestEntity>().Add(new TestEntity { Id = 2, Name = "Test Entity 2" });
                context.SaveChanges();
            }

            // Act: Update properties of both entities
            using (var context = new TestDbContext(_options))
            {
                var repository = new SqlRepository<TestEntity>(context, new NullLogger<SqlRepository<TestEntity>>());

                var entitiesToUpdate = new List<TestEntity>
                {
                    new TestEntity { Id = 1, Name = "Updated Name 1" },
                    new TestEntity { Id = 2, Name = "Updated Name 2" }
                };

                repository.UpdateRange(entitiesToUpdate);
            }

            // Assert: Verify that the properties of the requested entities are updated
            using (var context = new TestDbContext(_options))
            {
                var updatedEntity1 = context.Set<TestEntity>().Find(1);
                var updatedEntity2 = context.Set<TestEntity>().Find(2);

                Assert.NotNull(updatedEntity1);
                Assert.AreEqual("Updated Name 1", updatedEntity1.Name);
                Assert.NotNull(updatedEntity2);
                Assert.AreEqual("Updated Name 2", updatedEntity2.Name);
            }
        }

        [Test]
        public async Task UpdateRangeAsync_ChangesPropertiesOfModelsForRequestedEntities()
        {
            // Arrange: Add two entities to the database
            using (var context = new TestDbContext(_options))
            {
                context.Set<TestEntity>().Add(new TestEntity { Id = 1, Name = "Test Entity 1" });
                context.Set<TestEntity>().Add(new TestEntity { Id = 2, Name = "Test Entity 2" });
                await context.SaveChangesAsync();
            }

            // Act: Update properties of both entities
            using (var context = new TestDbContext(_options))
            {
                var repository = new SqlRepository<TestEntity>(context, new NullLogger<SqlRepository<TestEntity>>());

                var entitiesToUpdate = new List<TestEntity>
                {
                    new TestEntity { Id = 1, Name = "Updated Name 1" },
                    new TestEntity { Id = 2, Name = "Updated Name 2" }
                };

                await repository.UpdateRangeAsync(entitiesToUpdate);
            }

            // Assert: Verify that the properties of the requested entities are updated
            using (var context = new TestDbContext(_options))
            {
                var updatedEntity1 = await context.Set<TestEntity>().FindAsync(1);
                var updatedEntity2 = await context.Set<TestEntity>().FindAsync(2);

                Assert.NotNull(updatedEntity1);
                Assert.AreEqual("Updated Name 1", updatedEntity1.Name);
                Assert.NotNull(updatedEntity2);
                Assert.AreEqual("Updated Name 2", updatedEntity2.Name);
            }
        }

        [Test]
        public void UpdateRange_FailsIfAnyEntityWithRequestedIdsDoesNotExist()
        {
            // Arrange: Add an entity with ID 1 to the database
            using (var context = new TestDbContext(_options))
            {
                context.Set<TestEntity>().Add(new TestEntity { Id = 1, Name = "Test Entity 1" });
                context.SaveChanges();
            }

            // Act & Assert: Attempt to update a range of entities where one of the entities with requested IDs does not exist
            using (var context = new TestDbContext(_options))
            {
                var repository = new SqlRepository<TestEntity>(context, new NullLogger<SqlRepository<TestEntity>>());

                var entitiesToUpdate = new List<TestEntity>
                {
                    new TestEntity { Id = 1, Name = "Updated Name 1" }, // Existing entity
                    new TestEntity { Id = 2, Name = "Updated Name 2" }  // Non-existing entity
                };

                Assert.Throws<DbUpdateConcurrencyException>(() =>
                {
                    repository.UpdateRange(entitiesToUpdate);
                });
            }
        }

        [Test]
        public async Task UpdateRangeAsync_FailsIfAnyEntityWithRequestedIdsDoesNotExist()
        {
            // Arrange: Add an entity with ID 1 to the database
            using (var context = new TestDbContext(_options))
            {
                context.Set<TestEntity>().Add(new TestEntity { Id = 1, Name = "Test Entity 1" });
                await context.SaveChangesAsync();
            }

            // Act & Assert: Attempt to update a range of entities where one of the entities with requested IDs does not exist
            using (var context = new TestDbContext(_options))
            {
                var repository = new SqlRepository<TestEntity>(context, new NullLogger<SqlRepository<TestEntity>>());

                var entitiesToUpdate = new List<TestEntity>
                {
                    new TestEntity { Id = 1, Name = "Updated Name 1" }, // Existing entity
                    new TestEntity { Id = 2, Name = "Updated Name 2" }  // Non-existing entity
                };

                Assert.ThrowsAsync<DbUpdateConcurrencyException>(async () =>
                {
                    await repository.UpdateRangeAsync(entitiesToUpdate);
                });
            }
        }

        [Test]
        public void Delete_RemovesIntendedEntity()
        {
            // Arrange: Add two entities to the database
            using (var context = new TestDbContext(_options))
            {
                context.Set<TestEntity>().Add(new TestEntity { Id = 1, Name = "Test Entity 1" });
                context.Set<TestEntity>().Add(new TestEntity { Id = 2, Name = "Test Entity 2" });
                context.SaveChanges();
            }

            // Act: Delete one entity
            using (var context = new TestDbContext(_options))
            {
                var repository = new SqlRepository<TestEntity>(context, new NullLogger<SqlRepository<TestEntity>>());

                var entityToDelete = new TestEntity { Id = 1 };
                repository.Delete(entityToDelete);
            }

            // Assert: Verify that only the intended entity is deleted, and the other entity remains untouched
            using (var context = new TestDbContext(_options))
            {
                var deletedEntity = context.Set<TestEntity>().Find(1);
                var remainingEntity = context.Set<TestEntity>().Find(2);

                Assert.IsNull(deletedEntity); // Deleted entity should not exist
                Assert.NotNull(remainingEntity); // Remaining entity should still exist
            }
        }

        [Test]
        public async Task DeleteAsync_RemovesIntendedEntity()
        {
            // Arrange: Add two entities to the database
            using (var context = new TestDbContext(_options))
            {
                context.Set<TestEntity>().Add(new TestEntity { Id = 1, Name = "Test Entity 1" });
                context.Set<TestEntity>().Add(new TestEntity { Id = 2, Name = "Test Entity 2" });
                await context.SaveChangesAsync();
            }

            // Act: Delete one entity
            using (var context = new TestDbContext(_options))
            {
                var repository = new SqlRepository<TestEntity>(context, new NullLogger<SqlRepository<TestEntity>>());

                var entityToDelete = new TestEntity { Id = 1 };
                await repository.DeleteAsync(entityToDelete);
            }

            // Assert: Verify that only the intended entity is deleted, and the other entity remains untouched
            using (var context = new TestDbContext(_options))
            {
                var deletedEntity = await context.Set<TestEntity>().FindAsync(1);
                var remainingEntity = await context.Set<TestEntity>().FindAsync(2);

                Assert.IsNull(deletedEntity); // Deleted entity should not exist
                Assert.NotNull(remainingEntity); // Remaining entity should still exist
            }
        }

        [Test]
        public async Task DeleteRangeAsync_RemovesIntendedEntities()
        {
            // Arrange: Add three entities to the database
            using (var context = new TestDbContext(_options))
            {
                context.Set<TestEntity>().Add(new TestEntity { Id = 1, Name = "Test Entity 1" });
                context.Set<TestEntity>().Add(new TestEntity { Id = 2, Name = "Test Entity 2" });
                context.Set<TestEntity>().Add(new TestEntity { Id = 3, Name = "Test Entity 3" });
                await context.SaveChangesAsync();
            }

            // Act: Delete both entities
            using (var context = new TestDbContext(_options))
            {
                var repository = new SqlRepository<TestEntity>(context, new NullLogger<SqlRepository<TestEntity>>());

                var entitiesToDelete = new List<TestEntity>
                {
                    new TestEntity { Id = 1 },
                    new TestEntity { Id = 2 }
                };

                await repository.DeleteRangeAsync(entitiesToDelete);
            }

            // Assert: Verify that only the intended entities are deleted
            using (var context = new TestDbContext(_options))
            {
                var deletedEntity1 = await context.Set<TestEntity>().FindAsync(1);
                var deletedEntity2 = await context.Set<TestEntity>().FindAsync(2);
                var deletedEntity3 = await context.Set<TestEntity>().FindAsync(3);

                Assert.IsNull(deletedEntity1); // Deleted entity 1 should not exist
                Assert.IsNull(deletedEntity2); // Deleted entity 2 should not exist
                Assert.IsNotNull(deletedEntity3); // entity 3 should exist
            }
        }

        [Test]
        public void Delete_ThrowsExceptionIfEntityDoesNotExist()
        {
            // Arrange: No entities added to the database

            // Act & Assert: Attempt to delete a non-existing entity and verify that an exception is thrown
            using (var context = new TestDbContext(_options))
            {
                var repository = new SqlRepository<TestEntity>(context, new NullLogger<SqlRepository<TestEntity>>());

                var entityToDelete = new TestEntity { Id = 1 };

                Assert.Throws<DbUpdateConcurrencyException>(() =>
                {
                    repository.Delete(entityToDelete);
                });
            }
        }

        [Test]
        public void DeleteAsync_ThrowsExceptionIfEntityDoesNotExist()
        {
            // Arrange: No entities added to the database

            // Act & Assert: Attempt to delete a non-existing entity and verify that an exception is thrown
            using (var context = new TestDbContext(_options))
            {
                var repository = new SqlRepository<TestEntity>(context, new NullLogger<SqlRepository<TestEntity>>());

                var entityToDelete = new TestEntity { Id = 1 };

                Assert.ThrowsAsync<DbUpdateConcurrencyException>(async () =>
                {
                    await repository.DeleteAsync(entityToDelete);
                });
            }
        }
    }
}
