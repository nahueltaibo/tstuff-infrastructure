using Moq;
using TStuff.Application.Abstractions.Services;
using TStuff.Application.Tests.Model;
using TStuff.Application.Services;
using TStuff.Application.Abstractions.Data.Repositories;
using TStuff.Domain.Exceptions;
using TStuff.Domain.Queries;

namespace TStuff.Application.Tests.Services
{
    [TestFixture]
    public class UserEntityServiceTests
    {
        private const string CurrentUserId = "user-1";

        private Mock<IRepository<TestUserEntity>> _mockRepository;
        private Mock<IUserIdProvider> _mockUserIdProvider;
        private Mock<IAuthorizer<TestUserEntity>> _mockAuthorizer;
        private UserEntityService<TestUserEntity> _userEntityService;

        [SetUp]
        public void Setup()
        {
            _mockRepository = new Mock<IRepository<TestUserEntity>>();
            _mockUserIdProvider = new Mock<IUserIdProvider>();
            _mockUserIdProvider.Setup(p => p.GetUserId()).Returns(CurrentUserId);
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

        [Test]
        public async Task AddAsync_StampsCurrentUserAsOwner()
        {
            var entity = new TestUserEntity { Name = "Test Entity" };

            await _userEntityService.AddAsync(entity);

            Assert.That(entity.OwnerId, Is.EqualTo(CurrentUserId));
        }

        [Test]
        public async Task AddAsync_WithOwnerAlreadySet_DoesNotConsultTheProvider()
        {
            var entity = new TestUserEntity { Name = "Test Entity", OwnerId = "someone-else" };

            await _userEntityService.AddAsync(entity);

            Assert.That(entity.OwnerId, Is.EqualTo("someone-else"));
            _mockUserIdProvider.Verify(p => p.GetUserId(), Times.Never);
        }

        // An entity stored with no owner matches OwnerId == null in the ownership filters, which is
        // how an unauthenticated caller ends up reading it. Refuse to create one.
        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        public void AddAsync_WithNoAuthenticatedUser_ThrowsAndDoesNotPersist(string? userId)
        {
            _mockUserIdProvider.Setup(p => p.GetUserId()).Returns(userId);
            var entity = new TestUserEntity { Name = "Test Entity" };

            Assert.ThrowsAsync<NotAuthorizedException>(() => _userEntityService.AddAsync(entity));
            _mockRepository.Verify(r => r.AddAsync(It.IsAny<TestUserEntity>()), Times.Never);
        }

        [Test]
        public void AddRangeAsync_WithNoAuthenticatedUser_ThrowsAndDoesNotPersist()
        {
            _mockUserIdProvider.Setup(p => p.GetUserId()).Returns((string?)null);
            var entities = new List<TestUserEntity> { new TestUserEntity { Name = "Entity 1" } };

            Assert.ThrowsAsync<NotAuthorizedException>(() => _userEntityService.AddRangeAsync(entities));
            _mockRepository.Verify(r => r.AddRangeAsync(It.IsAny<IEnumerable<TestUserEntity>>()), Times.Never);
        }

        [Test]
        public void UpdateAsync_WithNoAuthenticatedUser_ThrowsAndDoesNotPersist()
        {
            _mockUserIdProvider.Setup(p => p.GetUserId()).Returns((string?)null);
            var entity = new TestUserEntity { Id = "1", Name = "Updated Entity" };

            Assert.ThrowsAsync<NotAuthorizedException>(() => _userEntityService.UpdateAsync(entity));
            _mockRepository.Verify(r => r.UpdateAsync(It.IsAny<TestUserEntity>()), Times.Never);
        }

        // ---------- paged read ----------

        // The paged read now awaits the repository async members instead of calling Count()/ToList()
        // directly. These cases pin the semantics that must not have changed, and in particular that the
        // authorization filter still narrows the set the count sees.

        // Description is [QuickSearchable] and the search expression calls ToLower() on it unguarded, so
        // every entity needs a non-null value for the search cases to exercise the pipeline rather than
        // trip over a null.
        private static List<TestUserEntity> Entities() => new()
        {
            new TestUserEntity { Id = "1", OwnerId = CurrentUserId, Name = "Alpha widget", Description = "first" },
            new TestUserEntity { Id = "2", OwnerId = "user-2", Name = "Beta gadget", Description = "second" },
            new TestUserEntity { Id = "3", OwnerId = CurrentUserId, Name = "Gamma widget", Description = "third" },
            new TestUserEntity { Id = "4", OwnerId = CurrentUserId, Name = "Delta gizmo", Description = "fourth" },
            new TestUserEntity { Id = "5", OwnerId = "user-3", Name = "Epsilon widget", Description = "fifth" }
        };

        private void SetupOwnedQuery()
        {
            _mockRepository.Setup(r => r.GetAll()).Returns(Entities().AsQueryable());
            _mockAuthorizer
                .Setup(a => a.ApplyAuthorizationFilter(It.IsAny<IQueryable<TestUserEntity>>()))
                .ReturnsAsync((IQueryable<TestUserEntity> query) => query.Where(e => e.OwnerId == CurrentUserId));
        }

        [Test]
        public async Task GetAllAsync_Paged_CountsOnlyTheAuthorizedSet()
        {
            SetupOwnedQuery();

            var response = await _userEntityService.GetAllAsync(new QueryParameters { Page = 1, PageSize = 2 });

            Assert.Multiple(() =>
            {
                Assert.That(response.Data.Select(e => e.Id), Is.EqualTo(new[] { "1", "3" }));
                Assert.That(response.Metadata.TotalItems, Is.EqualTo(3), "TotalItems must exclude entities the caller cannot see");
                Assert.That(response.Metadata.Page, Is.EqualTo(1));
                Assert.That(response.Metadata.PageSize, Is.EqualTo(2));
                Assert.That(response.Metadata.TotalPages, Is.EqualTo(2));
            });
        }

        [Test]
        public async Task GetAllAsync_Paged_AppliesSearchTermWithinTheAuthorizedSet()
        {
            SetupOwnedQuery();

            var response = await _userEntityService.GetAllAsync(new QueryParameters
            {
                SearchTerm = "widget",
                Page = 1,
                PageSize = 10
            });

            Assert.Multiple(() =>
            {
                Assert.That(response.Data.Select(e => e.Id), Is.EqualTo(new[] { "1", "3" }));
                Assert.That(response.Metadata.TotalItems, Is.EqualTo(2));
            });
        }

        [Test]
        public async Task GetAllAsync_Paged_SortsAndPagesWithinTheAuthorizedSet()
        {
            SetupOwnedQuery();

            var response = await _userEntityService.GetAllAsync(new QueryParameters
            {
                Sort = "[{\"property\":\"Name\",\"order\":\"desc\"}]",
                Page = 2,
                PageSize = 2
            });

            Assert.Multiple(() =>
            {
                Assert.That(response.Data.Select(e => e.Name), Is.EqualTo(new[] { "Alpha widget" }));
                Assert.That(response.Metadata.TotalItems, Is.EqualTo(3));
                Assert.That(response.Metadata.TotalPages, Is.EqualTo(2));
            });
        }
    }
}