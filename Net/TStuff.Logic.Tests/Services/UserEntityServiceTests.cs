using NUnit.Framework;
using Moq;
using TStuff.Logic.Services;
using TStuff.Logic.Services.Abstractions;
using TStuff.Data.Repositories.Abstractions;
using TStuff.Model.Exceptions;
using TStuff.Logic.Tests.Model;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace TStuff.Logic.Tests
{
    [TestFixture]
    public class UserEntityServiceTests
    {
        private Mock<IRepository<TestUserEntity>> _mockRepository;
        private Mock<IUserIdProvider> _mockUserIdProvider;
        private UserEntityService<TestUserEntity> _userEntityService;

        [SetUp]
        public void Setup()
        {
            _mockRepository = new Mock<IRepository<TestUserEntity>>();
            _mockUserIdProvider = new Mock<IUserIdProvider>();
            _userEntityService = new UserEntityService<TestUserEntity>(_mockRepository.Object, _mockUserIdProvider.Object);
        }

        [Test]
        public void Add_LoggedInUser_AddsEntity()
        {
            // Arrange
            var userId = "user123";
            var entity = new TestUserEntity { Name = "Test Entity" };
            _mockUserIdProvider.Setup(p => p.GetUserId()).Returns(userId);

            // Act
            _userEntityService.Add(entity);

            // Assert
            Assert.That(userId, Is.EqualTo(entity.OwnerId));
            _mockRepository.Verify(r => r.Add(entity), Times.Once);
        }

        [Test]
        public void Add_NotLoggedInUser_ThrowsNotAuthorizedException()
        {
            // Arrange
            var entity = new TestUserEntity { Name = "Test Entity" };
            _mockUserIdProvider.Setup(p => p.GetUserId()).Returns((string)null);

            // Act & Assert
            Assert.Throws<NotAuthorizedException>(() => _userEntityService.Add(entity));
            _mockRepository.Verify(r => r.Add(It.IsAny<TestUserEntity>()), Times.Never);
        }

        [Test]
        public async Task AddAsync_LoggedInUser_AddsEntity()
        {
            var userId = "user123";
            var entity = new TestUserEntity { Name = "Test Entity" };
            _mockUserIdProvider.Setup(p => p.GetUserId()).Returns(userId);

            await _userEntityService.AddAsync(entity);

            Assert.That(userId, Is.EqualTo(entity.OwnerId));
            _mockRepository.Verify(r => r.AddAsync(entity), Times.Once);
        }

        [Test]
        public void AddAsync_NotLoggedInUser_ThrowsNotAuthorizedException()
        {
            var entity = new TestUserEntity { Name = "Test Entity" };
            _mockUserIdProvider.Setup(p => p.GetUserId()).Returns((string)null);

            Assert.ThrowsAsync<NotAuthorizedException>(() => _userEntityService.AddAsync(entity));
            _mockRepository.Verify(r => r.AddAsync(It.IsAny<TestUserEntity>()), Times.Never);
        }

        [Test]
        public void AddRange_LoggedInUser_AddsEntities()
        {
            var userId = "user123";
            var entities = new List<TestUserEntity>
            {
                new TestUserEntity { Name = "Entity 1" },
                new TestUserEntity { Name = "Entity 2" }
            };
            _mockUserIdProvider.Setup(p => p.GetUserId()).Returns(userId);

            _userEntityService.AddRange(entities);

            Assert.That(entities, Has.All.Matches<TestUserEntity>(e => e.OwnerId == userId));
            _mockRepository.Verify(r => r.AddRange(entities), Times.Once);
        }

        [Test]
        public void AddRange_NotLoggedInUser_ThrowsNotAuthorizedException()
        {
            var entities = new List<TestUserEntity>
            {
                new TestUserEntity { Name = "Entity 1" },
                new TestUserEntity { Name = "Entity 2" }
            };
            _mockUserIdProvider.Setup(p => p.GetUserId()).Returns((string)null);

            Assert.Throws<NotAuthorizedException>(() => _userEntityService.AddRange(entities));
            _mockRepository.Verify(r => r.AddRange(It.IsAny<IEnumerable<TestUserEntity>>()), Times.Never);
        }

        [Test]
        public async Task AddRangeAsync_LoggedInUser_AddsEntities()
        {
            var userId = "user123";
            var entities = new List<TestUserEntity>
            {
                new TestUserEntity { Name = "Entity 1" },
                new TestUserEntity { Name = "Entity 2" }
            };
            _mockUserIdProvider.Setup(p => p.GetUserId()).Returns(userId);

            await _userEntityService.AddRangeAsync(entities);

            Assert.That(entities, Has.All.Matches<TestUserEntity>(e => e.OwnerId == userId));
            _mockRepository.Verify(r => r.AddRangeAsync(entities), Times.Once);
        }

        [Test]
        public void AddRangeAsync_NotLoggedInUser_ThrowsNotAuthorizedException()
        {
            var entities = new List<TestUserEntity>
            {
                new TestUserEntity { Name = "Entity 1" },
                new TestUserEntity { Name = "Entity 2" }
            };
            _mockUserIdProvider.Setup(p => p.GetUserId()).Returns((string)null);

            Assert.ThrowsAsync<NotAuthorizedException>(() => _userEntityService.AddRangeAsync(entities));
            _mockRepository.Verify(r => r.AddRangeAsync(It.IsAny<IEnumerable<TestUserEntity>>()), Times.Never);
        }

        [Test]
        public void Update_AuthorizedUser_UpdatesEntity()
        {
            var userId = "user123";
            var entity = new TestUserEntity { Id = "1", OwnerId = userId, Name = "Updated Entity" };
            _mockUserIdProvider.Setup(p => p.GetUserId()).Returns(userId);

            _mockRepository.Setup(r => r.GetById(entity.Id))
                .Returns(new TestUserEntity { Id = "1", OwnerId = userId });

            _userEntityService.Update(entity);

            _mockRepository.Verify(r => r.Update(entity), Times.Once);
        }

        [Test]
        public void Update_UnauthorizedUser_ThrowsNotAuthorizedException()
        {
            var userId = "user123";
            var entity = new TestUserEntity { Id = "1", OwnerId = "otherUser", Name = "Updated Entity" };
            _mockUserIdProvider.Setup(p => p.GetUserId()).Returns(userId);

            _mockRepository.Setup(r => r.GetById(entity.Id))
                .Returns(new TestUserEntity { Id = "1", OwnerId = "otherUser" });

            Assert.Throws<NotAuthorizedException>(() => _userEntityService.Update(entity));
            _mockRepository.Verify(r => r.Update(It.IsAny<TestUserEntity>()), Times.Never);
        }

        [Test]
        public async Task UpdateAsync_AuthorizedUser_UpdatesEntity()
        {
            var userId = "user123";
            var entity = new TestUserEntity { Id = "1", OwnerId = userId, Name = "Updated Entity" };
            _mockUserIdProvider.Setup(p => p.GetUserId()).Returns(userId);

            _mockRepository.Setup(r => r.GetByIdAsync(entity.Id))
                .ReturnsAsync(new TestUserEntity { Id = "1", OwnerId = userId });

            await _userEntityService.UpdateAsync(entity);

            _mockRepository.Verify(r => r.UpdateAsync(entity), Times.Once);
        }

        [Test]
        public void UpdateAsync_UnauthorizedUser_ThrowsNotAuthorizedException()
        {
            var userId = "user123";
            var entity = new TestUserEntity { Id = "1", OwnerId = "otherUser", Name = "Updated Entity" };
            _mockUserIdProvider.Setup(p => p.GetUserId()).Returns(userId);

            _mockRepository.Setup(r => r.GetByIdAsync(entity.Id))
                .ReturnsAsync(new TestUserEntity { Id = "1", OwnerId = "otherUser" });

            Assert.ThrowsAsync<NotAuthorizedException>(() => _userEntityService.UpdateAsync(entity));
            _mockRepository.Verify(r => r.UpdateAsync(It.IsAny<TestUserEntity>()), Times.Never);
        }

        [Test]
        public void UpdateRange_AuthorizedUser_UpdatesEntities()
        {
            var userId = "user123";
            var entities = new List<TestUserEntity>
            {
                new TestUserEntity { Id = "1", OwnerId = userId, Name = "Updated Entity 1" },
                new TestUserEntity { Id = "2", OwnerId = userId, Name = "Updated Entity 2" }
            };
            _mockUserIdProvider.Setup(p => p.GetUserId()).Returns(userId);

            _mockRepository.Setup(r => r.GetByIds(It.IsAny<string[]>()))
                .Returns(new List<TestUserEntity>
                {
                    new TestUserEntity { Id = "1", OwnerId = userId },
                    new TestUserEntity { Id = "2", OwnerId = userId }
                });

            _userEntityService.UpdateRange(entities);

            _mockRepository.Verify(r => r.UpdateRange(entities), Times.Once);
        }

        [Test]
        public void UpdateRange_UnauthorizedUser_ThrowsNotAuthorizedException()
        {
            var userId = "user123";
            var entities = new List<TestUserEntity>
            {
                new TestUserEntity { Id = "1", OwnerId = userId, Name = "Updated Entity 1" },
                new TestUserEntity { Id = "2", OwnerId = "otherUser", Name = "Updated Entity 2" }
            };
            _mockUserIdProvider.Setup(p => p.GetUserId()).Returns(userId);

            _mockRepository.Setup(r => r.GetByIds(It.IsAny<string[]>()))
                .Returns(new List<TestUserEntity>
                {
                    new TestUserEntity { Id = "1", OwnerId = userId },
                    new TestUserEntity { Id = "2", OwnerId = "otherUser" }
                });

            Assert.Throws<NotAuthorizedException>(() => _userEntityService.UpdateRange(entities));
            _mockRepository.Verify(r => r.UpdateRange(It.IsAny<IEnumerable<TestUserEntity>>()), Times.Never);
        }

        [Test]
        public async Task UpdateRangeAsync_AuthorizedUser_UpdatesEntities()
        {
            var userId = "user123";
            var entities = new List<TestUserEntity>
            {
                new TestUserEntity { Id = "1", OwnerId = userId, Name = "Updated Entity 1" },
                new TestUserEntity { Id = "2", OwnerId = userId, Name = "Updated Entity 2" }
            };
            _mockUserIdProvider.Setup(p => p.GetUserId()).Returns(userId);

            _mockRepository.Setup(r => r.GetByIdsAsync(It.IsAny<string[]>()))
                .ReturnsAsync(new List<TestUserEntity>
                {
                    new TestUserEntity { Id = "1", OwnerId = userId },
                    new TestUserEntity { Id = "2", OwnerId = userId }
                });

            await _userEntityService.UpdateRangeAsync(entities);

            _mockRepository.Verify(r => r.UpdateRangeAsync(entities), Times.Once);
        }

        [Test]
        public void UpdateRangeAsync_UnauthorizedUser_ThrowsNotAuthorizedException()
        {
            var userId = "user123";
            var entities = new List<TestUserEntity>
            {
                new TestUserEntity { Id = "1", OwnerId = userId, Name = "Updated Entity 1" },
                new TestUserEntity { Id = "2", OwnerId = "otherUser", Name = "Updated Entity 2" }
            };
            _mockUserIdProvider.Setup(p => p.GetUserId()).Returns(userId);

            _mockRepository.Setup(r => r.GetByIdsAsync(It.IsAny<string[]>()))
                .ReturnsAsync(new List<TestUserEntity>
                {
                    new TestUserEntity { Id = "1", OwnerId = userId },
                    new TestUserEntity { Id = "2", OwnerId = "otherUser" }
                });

            Assert.ThrowsAsync<NotAuthorizedException>(() => _userEntityService.UpdateRangeAsync(entities));
            _mockRepository.Verify(r => r.UpdateRangeAsync(It.IsAny<IEnumerable<TestUserEntity>>()), Times.Never);
        }

        [Test]
        public void Delete_AuthorizedUser_DeletesEntity()
        {
            var userId = "user123";
            var entity = new TestUserEntity { Id = "1", OwnerId = userId, Name = "Entity to Delete" };
            _mockUserIdProvider.Setup(p => p.GetUserId()).Returns(userId);

            _mockRepository.Setup(r => r.GetById(entity.Id))
                .Returns(new TestUserEntity { Id = "1", OwnerId = userId });

            _userEntityService.Delete(entity);

            _mockRepository.Verify(r => r.Delete(entity), Times.Once);
        }

        [Test]
        public void Delete_UnauthorizedUser_ThrowsNotAuthorizedException()
        {
            var userId = "user123";
            var entity = new TestUserEntity { Id = "1", OwnerId = "otherUser", Name = "Entity to Delete" };
            _mockUserIdProvider.Setup(p => p.GetUserId()).Returns(userId);

            _mockRepository.Setup(r => r.GetById(entity.Id))
                .Returns(new TestUserEntity { Id = "1", OwnerId = "otherUser" });

            Assert.Throws<NotAuthorizedException>(() => _userEntityService.Delete(entity));
            _mockRepository.Verify(r => r.Delete(It.IsAny<TestUserEntity>()), Times.Never);
        }

        [Test]
        public async Task DeleteAsync_AuthorizedUser_DeletesEntity()
        {
            var userId = "user123";
            var entity = new TestUserEntity { Id = "1", OwnerId = userId, Name = "Entity to Delete" };
            _mockUserIdProvider.Setup(p => p.GetUserId()).Returns(userId);

            _mockRepository.Setup(r => r.GetByIdAsync(entity.Id))
                .ReturnsAsync(new TestUserEntity { Id = "1", OwnerId = userId });

            await _userEntityService.DeleteAsync(entity);

            _mockRepository.Verify(r => r.DeleteAsync(entity), Times.Once);
        }

        [Test]
        public void DeleteAsync_UnauthorizedUser_ThrowsNotAuthorizedException()
        {
            var userId = "user123";
            var entity = new TestUserEntity { Id = "1", OwnerId = "otherUser", Name = "Entity to Delete" };
            _mockUserIdProvider.Setup(p => p.GetUserId()).Returns(userId);

            _mockRepository.Setup(r => r.GetByIdAsync(entity.Id))
                .ReturnsAsync(new TestUserEntity { Id = "1", OwnerId = "otherUser" });

            Assert.ThrowsAsync<NotAuthorizedException>(() => _userEntityService.DeleteAsync(entity));
            _mockRepository.Verify(r => r.DeleteAsync(It.IsAny<TestUserEntity>()), Times.Never);
        }

        [Test]
        public async Task DeleteRangeAsync_AuthorizedUser_DeletesEntities()
        {
            var userId = "user123";
            var entities = new List<TestUserEntity>
            {
                new TestUserEntity { Id = "1", OwnerId = userId, Name = "Entity to Delete 1" },
                new TestUserEntity { Id = "2", OwnerId = userId, Name = "Entity to Delete 2" }
            };
            _mockUserIdProvider.Setup(p => p.GetUserId()).Returns(userId);

            _mockRepository.Setup(r => r.GetByIdsAsync(It.IsAny<string[]>()))
                .ReturnsAsync(new List<TestUserEntity>
                {
                    new TestUserEntity { Id = "1", OwnerId = userId },
                    new TestUserEntity { Id = "2", OwnerId = userId }
                });

            await _userEntityService.DeleteRangeAsync(entities);

            _mockRepository.Verify(r => r.DeleteRangeAsync(entities), Times.Once);
        }

        [Test]
        public void DeleteRangeAsync_UnauthorizedUser_ThrowsNotAuthorizedException()
        {
            var userId = "user123";
            var entities = new List<TestUserEntity>
            {
                new TestUserEntity { Id = "1", OwnerId = userId, Name = "Entity to Delete 1" },
                new TestUserEntity { Id = "2", OwnerId = "otherUser", Name = "Entity to Delete 2" }
            };
            _mockUserIdProvider.Setup(p => p.GetUserId()).Returns(userId);

            _mockRepository.Setup(r => r.GetByIdsAsync(It.IsAny<string[]>()))
                .ReturnsAsync(new List<TestUserEntity>
                {
                    new TestUserEntity { Id = "1", OwnerId = userId },
                    new TestUserEntity { Id = "2", OwnerId = "otherUser" }
                });

            Assert.ThrowsAsync<NotAuthorizedException>(() => _userEntityService.DeleteRangeAsync(entities));
            _mockRepository.Verify(r => r.DeleteRangeAsync(It.IsAny<IList<TestUserEntity>>()), Times.Never);
        }

        [Test]
        public void AddRange_EmptyList_DoesNotThrowException()
        {
            var userId = "user123";
            var entities = new List<TestUserEntity>();
            _mockUserIdProvider.Setup(p => p.GetUserId()).Returns(userId);

            Assert.DoesNotThrow(() => _userEntityService.AddRange(entities));
            _mockRepository.Verify(r => r.AddRange(entities), Times.Once);
        }

        [Test]
        public void UpdateRange_EmptyList_DoesNotThrowException()
        {
            var userId = "user123";
            var entities = new List<TestUserEntity>();
            _mockUserIdProvider.Setup(p => p.GetUserId()).Returns(userId);

            Assert.DoesNotThrow(() => _userEntityService.UpdateRange(entities));
            _mockRepository.Verify(r => r.UpdateRange(entities), Times.Once);
        }

        [Test]
        public void DeleteRangeAsync_EmptyList_DoesNotThrowException()
        {
            var userId = "user123";
            var entities = new List<TestUserEntity>();
            _mockUserIdProvider.Setup(p => p.GetUserId()).Returns(userId);

            Assert.DoesNotThrowAsync(() => _userEntityService.DeleteRangeAsync(entities));
            _mockRepository.Verify(r => r.DeleteRangeAsync(entities), Times.Once);
        }
    }
}