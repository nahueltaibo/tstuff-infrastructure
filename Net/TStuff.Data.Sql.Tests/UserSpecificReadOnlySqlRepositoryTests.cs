using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using TStuff.Data.Repositories.Abstractions;
using TStuff.Data.Sql.Repositories;

namespace TStuff.Data.Sql.Tests
{
    [TestFixture]
    public class UserSpecificUserSpecificReadOnlyRepositoryTests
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
        public void GetById_Returns_Entity_For_Correct_User()
        {
            // Arrange
            var entityId1 = 1;
            var userId1 = "user1";
            var entity1 = new TestUserEntity { Id = entityId1, UserId = userId1 };
            var entity2 = new TestUserEntity { Id = 2, UserId = "user2" };

            using (var context = new TestDbContext(_options))
            {
                context.Add(entity1);
                context.Add(entity2);
                context.SaveChanges();
            }
            var mockUserIdProvider = new Mock<IUserIdProvider>();
            mockUserIdProvider.Setup(m => m.GetUserId()).Returns(userId1); // Set the user ID to user1
            var repository = new UserSpecificReadOnlySqlRepository<TestUserEntity>(new TestDbContext(_options), mockUserIdProvider.Object, new NullLogger<UserSpecificReadOnlySqlRepository<TestUserEntity>>());

            // Act
            var result = repository.GetById(entityId1);

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual(entityId1, result.Id);
        }

        [Test]
        public void GetById_Does_Not_Return_Entity_For_Different_User()
        {
            // Arrange
            var userId1 = "user1";
            var userId2 = "user2";
            var entityId = 1;
            var entity = new TestUserEntity { Id = entityId, UserId = userId2 }; // Entity belongs to userId2
            using (var context = new TestDbContext(_options))
            {
                context.Add(entity);
                context.SaveChanges();
            }
            var mockUserIdProvider = new Mock<IUserIdProvider>();
            mockUserIdProvider.Setup(m => m.GetUserId()).Returns(userId1); // Set the user ID to user1
            var repository = new UserSpecificReadOnlySqlRepository<TestUserEntity>(new TestDbContext(_options), mockUserIdProvider.Object, new NullLogger<UserSpecificReadOnlySqlRepository<TestUserEntity>>());

            // Act
            var result = repository.GetById(entityId);

            // Assert
            Assert.IsNull(result); // Ensure that null is returned, indicating that the entity does not belong to the current user
        }

        [Test]
        public async Task GetByIdsAsync_Returns_Entities_Belonging_To_Current_User()
        {
            // Arrange
            var userId = "user1";
            var ids = new List<int> { 1, 2, 3 };
            var entities = new List<TestUserEntity>
            {
                new TestUserEntity { Id = 1, UserId = userId },
                new TestUserEntity { Id = 2, UserId = userId },
                new TestUserEntity { Id = 3, UserId = "otherUser" } // Entity belonging to a different user
            };

            // Add entities to the database
            using (var context = new TestDbContext(_options))
            {
                await context.AddRangeAsync(entities);
                await context.SaveChangesAsync();
            }

            // Set up the mock UserIdProvider
            var mockUserIdProvider = new Mock<IUserIdProvider>();
            mockUserIdProvider.Setup(m => m.GetUserId()).Returns(userId);

            // Create the repository instance
            var repository = new UserSpecificReadOnlySqlRepository<TestUserEntity>(new TestDbContext(_options), mockUserIdProvider.Object, new NullLogger<ReadOnlySqlRepository<TestUserEntity>>());

            // Act
            var result = await repository.GetByIdsAsync(ids);

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual(2, result.Count()); // Ensure only entities belonging to the current user are returned
            Assert.IsTrue(result.All(e => ids.Contains(e.Id))); // Ensure all returned entities have the correct IDs
            Assert.IsTrue(result.All(e => e.UserId == userId)); // Ensure all returned entities have the correct user ID
        }

        [Test]
        public async Task GetByIdAsync_Returns_Entity_For_Correct_User()
        {
            // Arrange
            var entityId1 = 1;
            var userId1 = "user1";
            var entity1 = new TestUserEntity { Id = entityId1, UserId = userId1 };
            var entity2 = new TestUserEntity { Id = 2, UserId = "user2" };

            using (var context = new TestDbContext(_options))
            {
                context.Add(entity1);
                context.Add(entity2);
                context.SaveChanges();
            }
            var mockUserIdProvider = new Mock<IUserIdProvider>();
            mockUserIdProvider.Setup(m => m.GetUserId()).Returns(userId1); // Set the user ID to user1
            var repository = new UserSpecificReadOnlySqlRepository<TestUserEntity>(new TestDbContext(_options), mockUserIdProvider.Object, new NullLogger<UserSpecificReadOnlySqlRepository<TestUserEntity>>());

            // Act
            var result = await repository.GetByIdAsync(entityId1);

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual(entityId1, result.Id);
        }

        [Test]
        public async Task GetByIdAsync_Does_Not_Return_Entity_For_Different_User()
        {
            // Arrange
            var userId1 = "user1";
            var userId2 = "user2";
            var entityId = 1;
            var entity = new TestUserEntity { Id = entityId, UserId = userId2 }; // Entity belongs to userId2
            using (var context = new TestDbContext(_options))
            {
                context.Add(entity);
                context.SaveChanges();
            }
            var mockUserIdProvider = new Mock<IUserIdProvider>();
            mockUserIdProvider.Setup(m => m.GetUserId()).Returns(userId1); // Set the user ID to user1
            var repository = new UserSpecificReadOnlySqlRepository<TestUserEntity>(new TestDbContext(_options), mockUserIdProvider.Object, new NullLogger<UserSpecificReadOnlySqlRepository<TestUserEntity>>());

            // Act
            var result = await repository.GetByIdAsync(entityId);

            // Assert
            Assert.IsNull(result); // Ensure that null is returned, indicating that the entity does not belong to the current user
        }

        [Test]
        public void GetAll_Returns_Entities_For_Correct_User()
        {
            // Arrange
            var userId1 = "user1";
            var userId2 = "user2";
            var entity1 = new TestUserEntity { Id = 1, UserId = userId1 };
            var entity2 = new TestUserEntity { Id = 2, UserId = userId1 };
            var entity3 = new TestUserEntity { Id = 3, UserId = userId2 }; // This entity should not be returned

            using (var context = new TestDbContext(_options))
            {
                context.Add(entity1);
                context.Add(entity2);
                context.Add(entity3);
                context.SaveChanges();
            }

            var mockUserIdProvider = new Mock<IUserIdProvider>();
            mockUserIdProvider.Setup(m => m.GetUserId()).Returns(userId1); // Set the user ID to user1
            var repository = new UserSpecificReadOnlySqlRepository<TestUserEntity>(new TestDbContext(_options), mockUserIdProvider.Object, new NullLogger<UserSpecificReadOnlySqlRepository<TestUserEntity>>());

            // Act
            var results = repository.GetAll().ToList();

            // Assert
            Assert.IsNotNull(results);
            Assert.AreEqual(2, results.Count); // Ensure that only 2 entities belonging to the current user are returned
        }

        [Test]
        public async Task GetAllAsync_Returns_Entities_Belonging_To_Current_User()
        {
            // Arrange
            var userId = "user1";
            var entities = new List<TestUserEntity>
            {
                new TestUserEntity { Id = 1, UserId = userId },
                new TestUserEntity { Id = 2, UserId = userId },
                new TestUserEntity { Id = 3, UserId = "otherUser" } // Entity belonging to a different user
            };

            // Add entities to the database
            using (var context = new TestDbContext(_options))
            {
                await context.AddRangeAsync(entities);
                await context.SaveChangesAsync();
            }

            // Set up the mock UserIdProvider
            var mockUserIdProvider = new Mock<IUserIdProvider>();
            mockUserIdProvider.Setup(m => m.GetUserId()).Returns(userId);

            // Create the repository instance
            var repository = new UserSpecificReadOnlySqlRepository<TestUserEntity>(new TestDbContext(_options), mockUserIdProvider.Object, new NullLogger<ReadOnlySqlRepository<TestUserEntity>>());

            // Act
            var response = await repository.GetAllAsync();

            // Assert
            Assert.IsNotNull(response);
            Assert.IsNotNull(response.Data);
            Assert.AreEqual(2, response.Data.Count()); // Ensure only entities belonging to the current user are returned
            Assert.IsTrue(response.Data.All(e => e.UserId == userId)); // Ensure all returned entities have the correct user ID
        }
    }
}