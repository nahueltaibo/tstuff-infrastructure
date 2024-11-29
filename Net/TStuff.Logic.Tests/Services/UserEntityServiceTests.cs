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
        private Mock<IAuthorizer<TestUserEntity>> _mockAuthorizer;
        private UserEntityService<TestUserEntity> _userEntityService;

        [SetUp]
        public void Setup()
        {
            _mockRepository = new Mock<IRepository<TestUserEntity>>();
            _mockUserIdProvider = new Mock<IUserIdProvider>();
            _mockAuthorizer = new Mock<IAuthorizer<TestUserEntity>>();
            _userEntityService = new UserEntityService<TestUserEntity>(_mockRepository.Object, _mockUserIdProvider.Object, _mockAuthorizer.Object);
        }

        [Test]
        public async Task AddAsync_AuthorizedUser_AddsEntity()
        {
            // Arrange
            var entity = new TestUserEntity { Name = "Test Entity" };
            _mockAuthorizer.Setup(a => a.EnsureUserCanCreateAsync(entity)).Verifiable();

            // Act
            await _userEntityService.AddAsync(entity);

            // Assert
            _mockAuthorizer.Verify(a => a.EnsureUserCanCreateAsync(entity), Times.Once);
            _mockRepository.Verify(r => r.AddAsync(entity), Times.Once);
        }

        [Test]
        public async Task AddRangeAsync_AuthorizedUser_AddsEntities()
        {
            // Arrange
            var entities = new List<TestUserEntity>
            {
                new TestUserEntity { Name = "Entity 1" },
                new TestUserEntity { Name = "Entity 2" }
            };
            _mockAuthorizer.Setup(a => a.EnsureUserCanCreateAsync(entities)).Verifiable();

            // Act
            await _userEntityService.AddRangeAsync(entities);

            // Assert
            _mockAuthorizer.Verify(a => a.EnsureUserCanCreateAsync(entities), Times.Once);
            _mockRepository.Verify(r => r.AddRangeAsync(entities), Times.Once);
        }

        [Test]
        public async Task UpdateAsync_AuthorizedUser_UpdatesEntity()
        {
            // Arrange
            var entity = new TestUserEntity { Id = "1", Name = "Updated Entity" };
            _mockAuthorizer.Setup(a => a.EnsureUserCanUpdateAsync(entity)).Verifiable();

            // Act
            await _userEntityService.UpdateAsync(entity);

            // Assert
            _mockAuthorizer.Verify(a => a.EnsureUserCanUpdateAsync(entity), Times.Once);
            _mockRepository.Verify(r => r.UpdateAsync(entity), Times.Once);
        }

        [Test]
        public async Task UpdateRangeAsync_AuthorizedUser_UpdatesEntities()
        {
            // Arrange
            var entities = new List<TestUserEntity>
            {
                new TestUserEntity { Id = "1", Name = "Updated Entity 1" },
                new TestUserEntity { Id = "2", Name = "Updated Entity 2" }
            };
            _mockAuthorizer.Setup(a => a.EnsureUserCanUpdateAsync(entities)).Verifiable();

            // Act
            await _userEntityService.UpdateRangeAsync(entities);

            // Assert
            _mockAuthorizer.Verify(a => a.EnsureUserCanUpdateAsync(entities), Times.Once);
            _mockRepository.Verify(r => r.UpdateRangeAsync(entities), Times.Once);
        }

        [Test]
        public async Task DeleteAsync_AuthorizedUser_DeletesEntity()
        {
            // Arrange
            var entity = new TestUserEntity { Id = "1", Name = "Entity to Delete" };
            _mockAuthorizer.Setup(a => a.EnsureUserCanDeleteAsync(entity)).Verifiable();

            // Act
            await _userEntityService.DeleteAsync(entity);

            // Assert
            _mockAuthorizer.Verify(a => a.EnsureUserCanDeleteAsync(entity), Times.Once);
            _mockRepository.Verify(r => r.DeleteAsync(entity), Times.Once);
        }

        [Test]
        public async Task DeleteRangeAsync_AuthorizedUser_DeletesEntities()
        {
            // Arrange
            var entities = new List<TestUserEntity>
            {
                new TestUserEntity { Id = "1", Name = "Entity to Delete 1" },
                new TestUserEntity { Id = "2", Name = "Entity to Delete 2" }
            };
            _mockAuthorizer.Setup(a => a.EnsureUserCanDeleteAsync(entities)).Verifiable();

            // Act
            await _userEntityService.DeleteRangeAsync(entities);

            // Assert
            _mockAuthorizer.Verify(a => a.EnsureUserCanDeleteAsync(entities), Times.Once);
            _mockRepository.Verify(r => r.DeleteRangeAsync(entities), Times.Once);
        }

        [Test]
        public async Task AddRangeAsync_EmptyList_DoesNotThrowException()
        {
            // Arrange
            var entities = new List<TestUserEntity>();
            _mockAuthorizer.Setup(a => a.EnsureUserCanCreateAsync(entities)).Verifiable();

            // Act & Assert
            await _userEntityService.AddRangeAsync(entities);
            _mockAuthorizer.Verify(a => a.EnsureUserCanCreateAsync(entities), Times.Once);
            _mockRepository.Verify(r => r.AddRangeAsync(entities), Times.Once);
        }

        [Test]
        public async Task UpdateRangeAsync_EmptyList_DoesNotThrowException()
        {
            // Arrange
            var entities = new List<TestUserEntity>();
            _mockAuthorizer.Setup(a => a.EnsureUserCanUpdateAsync(entities)).Verifiable();

            // Act & Assert
            await _userEntityService.UpdateRangeAsync(entities);
            _mockAuthorizer.Verify(a => a.EnsureUserCanUpdateAsync(entities), Times.Once);
            _mockRepository.Verify(r => r.UpdateRangeAsync(entities), Times.Once);
        }

        [Test]
        public async Task DeleteRangeAsync_EmptyList_DoesNotThrowException()
        {
            // Arrange
            var entities = new List<TestUserEntity>();
            _mockAuthorizer.Setup(a => a.EnsureUserCanDeleteAsync(entities)).Verifiable();

            // Act & Assert
            await _userEntityService.DeleteRangeAsync(entities);
            _mockAuthorizer.Verify(a => a.EnsureUserCanDeleteAsync(entities), Times.Once);
            _mockRepository.Verify(r => r.DeleteRangeAsync(entities), Times.Once);
        }

        [Test]
        public async Task Service_WithoutAuthorizer_SkipsAuthorization()
        {
            // Arrange
            var serviceWithoutAuthorizer = new UserEntityService<TestUserEntity>(_mockRepository.Object, _mockUserIdProvider.Object);
            var entity = new TestUserEntity { Name = "Test Entity" };

            // Act
            await serviceWithoutAuthorizer.AddAsync(entity);

            // Assert
            _mockRepository.Verify(r => r.AddAsync(entity), Times.Once);
        }
    }
}