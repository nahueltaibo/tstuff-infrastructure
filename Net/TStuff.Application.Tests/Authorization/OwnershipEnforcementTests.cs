using Moq;
using TStuff.Application.Abstractions.Authorization;
using TStuff.Application.Abstractions.Data.Repositories;
using TStuff.Application.Abstractions.Services;
using TStuff.Application.Services;
using TStuff.Application.Tests.Model;
using TStuff.Domain.Exceptions;

namespace TStuff.Application.Tests.Authorization
{
    /// <summary>
    /// Covers what happens when there is no authenticated user.
    /// </summary>
    /// <remarks>
    /// The authorizers used to read <see cref="IUserIdProvider.GetUserId"/> without checking it.
    /// A null id then flowed straight into <c>OwnerId == userId</c>, so a caller with no identity
    /// matched every entity that had no owner instead of being refused.
    /// </remarks>
    [TestFixture]
    public class OwnershipEnforcementTests
    {
        private const string CurrentUserId = "user-1";
        private const string JobUserId = "system|jobs";

        private Mock<IUserIdProvider> _userIdProvider;
        private Mock<IJobAuthenticationService> _jobAuthentication;

        private static readonly TestUserEntity[] Entities =
        {
            new TestUserEntity { Id = "a", OwnerId = CurrentUserId },
            new TestUserEntity { Id = "b", OwnerId = "user-2" },
            new TestUserEntity { Id = "c", OwnerId = null }
        };

        [SetUp]
        public void Setup()
        {
            _userIdProvider = new Mock<IUserIdProvider>();
            _userIdProvider.Setup(p => p.GetUserId()).Returns(CurrentUserId);

            _jobAuthentication = new Mock<IJobAuthenticationService>();
            _jobAuthentication.Setup(s => s.GetJobUserId()).Returns(JobUserId);
        }

        private OwnerAuthorizer<TestUserEntity> Owner() => new(_userIdProvider.Object);

        private OwnerOrJobAuthorizer<TestUserEntity> OwnerOrJob() =>
            new(_userIdProvider.Object, _jobAuthentication.Object);

        // ---------- OwnerAuthorizer ----------

        [Test]
        public async Task OwnerAuthorizer_FiltersToTheCurrentUser()
        {
            var result = await Owner().ApplyAuthorizationFilter(Entities.AsQueryable());

            Assert.That(result.Select(e => e.Id), Is.EqualTo(new[] { "a" }));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        public void OwnerAuthorizer_WithNoUser_RefusesInsteadOfMatchingUnownedEntities(string? userId)
        {
            _userIdProvider.Setup(p => p.GetUserId()).Returns(userId);

            Assert.ThrowsAsync<NotAuthorizedException>(
                () => Owner().ApplyAuthorizationFilter(Entities.AsQueryable()));
        }

        [TestCase(null)]
        [TestCase("")]
        public void OwnerAuthorizer_WithNoUser_RefusesToReadAnUnownedEntity(string? userId)
        {
            _userIdProvider.Setup(p => p.GetUserId()).Returns(userId);
            var unowned = new TestUserEntity { Id = "c", OwnerId = null };

            Assert.ThrowsAsync<NotAuthorizedException>(() => Owner().EnsureUserCanReadAsync(unowned));
        }

        [Test]
        public void OwnerAuthorizer_RefusesAnotherUsersEntity()
        {
            var theirs = new TestUserEntity { Id = "b", OwnerId = "user-2" };

            Assert.ThrowsAsync<NotAuthorizedException>(() => Owner().EnsureUserCanReadAsync(theirs));
        }

        // ---------- OwnerOrJobAuthorizer ----------

        [Test]
        public async Task OwnerOrJobAuthorizer_JobUserSeesEverything()
        {
            _userIdProvider.Setup(p => p.GetUserId()).Returns(JobUserId);

            var result = await OwnerOrJob().ApplyAuthorizationFilter(Entities.AsQueryable());

            Assert.That(result.Count(), Is.EqualTo(Entities.Length));
        }

        [Test]
        public async Task OwnerOrJobAuthorizer_RegularUserSeesOnlyTheirOwn()
        {
            var result = await OwnerOrJob().ApplyAuthorizationFilter(Entities.AsQueryable());

            Assert.That(result.Select(e => e.Id), Is.EqualTo(new[] { "a" }));
        }

        // JobAuthenticationOptions.SystemUserId defaults to string.Empty, so an application that
        // never configured job authentication has a blank job id. A blank caller id must not
        // match it and be promoted to the job identity.
        [TestCase(null, null)]
        [TestCase("", "")]
        [TestCase("   ", "  ")]
        public void OwnerOrJobAuthorizer_BlankJobIdIsNeverAMatch(string? userId, string? jobUserId)
        {
            _userIdProvider.Setup(p => p.GetUserId()).Returns(userId);
            _jobAuthentication.Setup(s => s.GetJobUserId()).Returns(jobUserId);

            Assert.ThrowsAsync<NotAuthorizedException>(
                () => OwnerOrJob().ApplyAuthorizationFilter(Entities.AsQueryable()));
        }

        [Test]
        public void OwnerOrJobAuthorizer_UnconfiguredJobIdDoesNotGrantBypassToARealUser()
        {
            _jobAuthentication.Setup(s => s.GetJobUserId()).Returns(string.Empty);
            var theirs = new TestUserEntity { Id = "b", OwnerId = "user-2" };

            Assert.ThrowsAsync<NotAuthorizedException>(() => OwnerOrJob().EnsureUserCanReadAsync(theirs));
        }

        // ---------- read path ----------

        // GetByIdAsync used to call EnsureUserCanReadAsync without awaiting it, so the rejection
        // surfaced on a discarded task and the entity was returned to the caller regardless.
        [Test]
        public void GetByIdAsync_AwaitsTheAuthorizationCheck()
        {
            var theirs = new TestUserEntity { Id = "b", OwnerId = "user-2" };

            var repository = new Mock<IReadOnlyRepository<TestUserEntity>>();
            repository.Setup(r => r.GetByIdAsync("b")).ReturnsAsync(theirs);

            var service = new UserEntityReadOnlyService<TestUserEntity>(
                repository.Object, _userIdProvider.Object, Owner());

            Assert.ThrowsAsync<NotAuthorizedException>(() => service.GetByIdAsync("b"));
        }

        [Test]
        public async Task GetByIdAsync_ReturnsTheCallersOwnEntity()
        {
            var mine = new TestUserEntity { Id = "a", OwnerId = CurrentUserId };

            var repository = new Mock<IReadOnlyRepository<TestUserEntity>>();
            repository.Setup(r => r.GetByIdAsync("a")).ReturnsAsync(mine);

            var service = new UserEntityReadOnlyService<TestUserEntity>(
                repository.Object, _userIdProvider.Object, Owner());

            Assert.That(await service.GetByIdAsync("a"), Is.SameAs(mine));
        }
    }
}
