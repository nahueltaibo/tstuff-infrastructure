using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using TStuff.Data.Repositories.Abstractions;
using TStuff.Data.Sql.Repositories;

namespace TStuff.Data.Sql.Tests
{
    [TestFixture]
    internal class UserSpecificSqlRepositoryTests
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
        public void Add_Sets_Entity_UserId_Correctly()
        {
            // Arrange
            var userId = "user1";
            var entity = new TestUserEntity();

            var mockUserIdProvider = new Mock<IUserIdProvider>();
            mockUserIdProvider.Setup(m => m.GetUserId()).Returns(userId); // Set the user ID to user1
            var repository = new UserSpecificSqlRepository<TestUserEntity>(new TestDbContext(_options), mockUserIdProvider.Object, new NullLogger<UserSpecificSqlRepository<TestUserEntity>>());

            // Act
            repository.Add(entity);

            // Assert
            Assert.AreEqual(userId, entity.UserId); // Ensure that the entity's UserId is set correctly
        }

        [Test]
        public async Task AddAsync_Sets_Entity_UserId_Correctly()
        {
            // Arrange
            var userId = "user1";
            var entity = new TestUserEntity();

            var mockUserIdProvider = new Mock<IUserIdProvider>();
            mockUserIdProvider.Setup(m => m.GetUserId()).Returns(userId); // Set the user ID to user1
            var repository = new UserSpecificSqlRepository<TestUserEntity>(new TestDbContext(_options), mockUserIdProvider.Object, new NullLogger<UserSpecificSqlRepository<TestUserEntity>>());

            // Act
            await repository.AddAsync(entity);

            // Assert
            Assert.AreEqual(userId, entity.UserId); // Ensure that the entity's UserId is set correctly
        }

        [Test]
        public void AddRange_Sets_Entities_UserId_Correctly()
        {
            // Arrange
            var userId = "user1";
            var entities = new List<TestUserEntity>
            {
                new TestUserEntity(),
                new TestUserEntity(),
                new TestUserEntity()
            };

            var mockUserIdProvider = new Mock<IUserIdProvider>();
            mockUserIdProvider.Setup(m => m.GetUserId()).Returns(userId); // Set the user ID to user1
            var repository = new UserSpecificSqlRepository<TestUserEntity>(new TestDbContext(_options), mockUserIdProvider.Object, new NullLogger<UserSpecificSqlRepository<TestUserEntity>>());

            // Act
            repository.AddRange(entities);

            // Assert
            foreach (var entity in entities)
            {
                Assert.AreEqual(userId, entity.UserId); // Ensure that each entity's UserId is set correctly
            }
        }

        [Test]
        public async Task AddRangeAsync_Sets_Entities_UserId_Correctly()
        {
            // Arrange
            var userId = "user1";
            var entities = new List<TestUserEntity>
            {
                new TestUserEntity(),
                new TestUserEntity(),
                new TestUserEntity()
            };

            var mockUserIdProvider = new Mock<IUserIdProvider>();
            mockUserIdProvider.Setup(m => m.GetUserId()).Returns(userId); // Set the user ID to user1
            var repository = new UserSpecificSqlRepository<TestUserEntity>(new TestDbContext(_options), mockUserIdProvider.Object, new NullLogger<UserSpecificSqlRepository<TestUserEntity>>());

            // Act
            await repository.AddRangeAsync(entities);

            // Assert
            foreach (var entity in entities)
            {
                Assert.AreEqual(userId, entity.UserId); // Ensure that each entity's UserId is set correctly
            }
        }

        [Test]
        public void Update_Throws_Exception_If_Entity_Does_Not_Belong_To_Current_User()
        {
            // Arrange
            var userId1 = "user1";
            var userId2 = "user2";
            var entity = new TestUserEntity { Id = 1, UserId = userId2 }; // Entity belongs to userId2

            var mockUserIdProvider = new Mock<IUserIdProvider>();
            mockUserIdProvider.Setup(m => m.GetUserId()).Returns(userId1); // Set the user ID to user1
            var repository = new UserSpecificSqlRepository<TestUserEntity>(new TestDbContext(_options), mockUserIdProvider.Object, new NullLogger<UserSpecificSqlRepository<TestUserEntity>>());

            // Act & Assert
            Assert.Throws<UnauthorizedAccessException>(() => repository.Update(entity));
        }

        [Test]
        public void UpdateAsync_Throws_Exception_If_Entity_Does_Not_Belong_To_Current_User()
        {
            // Arrange
            var userId1 = "user1";
            var userId2 = "user2";
            var entity = new TestUserEntity { Id = 1, UserId = userId2 }; // Entity belongs to userId2

            var mockUserIdProvider = new Mock<IUserIdProvider>();
            mockUserIdProvider.Setup(m => m.GetUserId()).Returns(userId1); // Set the user ID to user1
            var repository = new UserSpecificSqlRepository<TestUserEntity>(new TestDbContext(_options), mockUserIdProvider.Object, new NullLogger<UserSpecificSqlRepository<TestUserEntity>>());

            // Act & Assert
            Assert.ThrowsAsync<UnauthorizedAccessException>(async () => await repository.UpdateAsync(entity));
        }

        [Test]
        public void UpdateRange_Throws_Exception_If_Any_Entity_Does_Not_Belong_To_Current_User()
        {
            // Arrange
            var userId1 = "user1";
            var userId2 = "user2";
            var entities = new List<TestUserEntity>
            {
                new TestUserEntity { Id = 1, UserId = userId1 },
                new TestUserEntity { Id = 2, UserId = userId2 } // Entity belongs to userId2
            };

            var mockUserIdProvider = new Mock<IUserIdProvider>();
            mockUserIdProvider.Setup(m => m.GetUserId()).Returns(userId1); // Set the user ID to user1
            var repository = new UserSpecificSqlRepository<TestUserEntity>(new TestDbContext(_options), mockUserIdProvider.Object, new NullLogger<UserSpecificSqlRepository<TestUserEntity>>());

            // Act & Assert
            Assert.Throws<UnauthorizedAccessException>(() => repository.UpdateRange(entities));
        }

        [Test]
        public void UpdateRangeAsync_Throws_Exception_If_Any_Entity_Does_Not_Belong_To_Current_User()
        {
            // Arrange
            var userId1 = "user1";
            var userId2 = "user2";
            var entities = new List<TestUserEntity>
            {
                new TestUserEntity { Id = 1, UserId = userId1 },
                new TestUserEntity { Id = 2, UserId = userId2 } // Entity belongs to userId2
            };

            var mockUserIdProvider = new Mock<IUserIdProvider>();
            mockUserIdProvider.Setup(m => m.GetUserId()).Returns(userId1); // Set the user ID to user1
            var repository = new UserSpecificSqlRepository<TestUserEntity>(new TestDbContext(_options), mockUserIdProvider.Object, new NullLogger<UserSpecificSqlRepository<TestUserEntity>>());

            // Act & Assert
            Assert.ThrowsAsync<UnauthorizedAccessException>(async () => await repository.UpdateRangeAsync(entities));
        }
    }
}
