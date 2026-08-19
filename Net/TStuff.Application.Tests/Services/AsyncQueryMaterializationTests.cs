using Moq;
using TStuff.Application.Abstractions.Data.Repositories;
using TStuff.Application.Abstractions.Services;
using TStuff.Application.Services;
using TStuff.Application.Tests.Helpers;
using TStuff.Application.Tests.Model;
using TStuff.Domain.Queries;

namespace TStuff.Application.Tests.Services
{
    /// <summary>
    /// Covers the async materialization contract that <c>ReadOnlyService</c> and
    /// <c>UserEntityReadOnlyService</c> drive through <c>IReadOnlyRepository.TryCountAsync</c> /
    /// <c>TryMaterializeAsync</c>.
    /// </summary>
    /// <remarks>
    /// The paged read used to call <c>Count()</c> and <c>ToList()</c> synchronously behind an
    /// <c>Async</c> suffix that awaited nothing, blocking a thread pool thread per round trip. Both
    /// members return nullable types on purpose: <c>null</c> means "not materialized asynchronously —
    /// caller, use the synchronous path", and it is that sentinel which makes an unconfigured mock
    /// correct by construction rather than silently wrong. See the F3 test below.
    /// </remarks>
    [TestFixture]
    public class AsyncQueryMaterializationTests
    {
        private const string CurrentUserId = "user-1";

        private static List<TestEntity> Entities() => new()
        {
            new TestEntity { Id = "1", Name = "Alpha widget", Description = "first", SensitiveData = "s1" },
            new TestEntity { Id = "2", Name = "Beta gadget", Description = "second", SensitiveData = "s2" },
            new TestEntity { Id = "3", Name = "Gamma widget", Description = "third", SensitiveData = "s3" },
            new TestEntity { Id = "4", Name = "Delta gizmo", Description = "fourth", SensitiveData = "s4" },
            new TestEntity { Id = "5", Name = "Epsilon widget", Description = "fifth", SensitiveData = "s5" }
        };

        private static List<TestDocument> Documents() => new()
        {
            new TestDocument { Id = "1", Name = "Alpha", Value = 10 },
            new TestDocument { Id = "2", Name = "Bravo", Value = 20 },
            new TestDocument { Id = "3", Name = "Charlie", Value = 30 },
            new TestDocument { Id = "4", Name = "Delta", Value = 40 },
            new TestDocument { Id = "5", Name = "Echo", Value = 50 }
        };

        private static List<TestUserEntity> UserEntities() => new()
        {
            new TestUserEntity { Id = "1", OwnerId = CurrentUserId, Name = "Alpha widget", Description = "first" },
            new TestUserEntity { Id = "2", OwnerId = "user-2", Name = "Beta gadget", Description = "second" },
            new TestUserEntity { Id = "3", OwnerId = CurrentUserId, Name = "Gamma widget", Description = "third" },
            new TestUserEntity { Id = "4", OwnerId = "user-2", Name = "Delta gizmo", Description = "fourth" },
            new TestUserEntity { Id = "5", OwnerId = "user-3", Name = "Epsilon widget", Description = "fifth" }
        };

        private static Mock<IUserIdProvider> UserIdProvider()
        {
            var provider = new Mock<IUserIdProvider>();
            provider.Setup(p => p.GetUserId()).Returns(CurrentUserId);
            return provider;
        }

        // ---------- (1) default interface implementation ----------

        // A downstream type that implements IReadOnlyRepository by hand and never heard of the new
        // members must keep working unmodified. It inherits the default implementations, which do the
        // synchronous work.
        [Test]
        public async Task PagedRead_WithHandWrittenRepositoryThatDoesNotOverride_UsesTheDefaultImplementation()
        {
            var repository = new FakeReadOnlyRepository<TestEntity>(Entities());
            var service = new ReadOnlyService<TestEntity>(repository);

            var response = await service.GetAllAsync(new QueryParameters { Page = 2, PageSize = 2 });

            Assert.Multiple(() =>
            {
                Assert.That(response.Data.Select(e => e.Id), Is.EqualTo(new[] { "3", "4" }));
                Assert.That(response.Metadata.TotalItems, Is.EqualTo(5));
                Assert.That(response.Metadata.Page, Is.EqualTo(2));
                Assert.That(response.Metadata.PageSize, Is.EqualTo(2));
                Assert.That(response.Metadata.TotalPages, Is.EqualTo(3));
                Assert.That(repository.PostProcessCallCount, Is.EqualTo(1), "decryption must still run after materialization");
            });
        }

        // ---------- (2) the F3 regression guard ----------

        // Moq intercepts default interface members, so the default body does NOT run for a loose mock;
        // Moq returns its own default value instead. With a non-nullable Task<int> that default is 0 —
        // a silently wrong TotalItems that nothing surfaces. The nullable contract makes Moq's default
        // coincide with the "not handled" sentinel, so the service falls back and stays correct.
        //
        // This test fails against a non-nullable contract shape. Do not weaken it to "does not throw":
        // the wrong-count case is the actual hazard and would pass such an assertion.
        // Pins the mechanism the test above depends on, not just its outcome. The test above would still
        // pass if a future Moq started running the default interface bodies, because the fallback and the
        // default body produce the same answer; this one fails and tells you the premise changed.
        [Test]
        public async Task UnconfiguredLooseMock_ReturnsTheNullSentinelRatherThanRunningTheDefaultBody()
        {
            var query = Documents().AsQueryable();
            var repository = new Mock<IReadOnlyRepository<TestDocument>>();

            var count = await repository.Object.TryCountAsync(query);
            var materialized = await repository.Object.TryMaterializeAsync(query);

            Assert.Multiple(() =>
            {
                Assert.That(count, Is.Null, "Moq intercepts the default interface member and yields its own default");
                Assert.That(materialized, Is.Null);
            });
        }

        // Uses TestDocument rather than the internal TestEntity because Castle DynamicProxy cannot proxy
        // a closed generic over an internal type from this assembly.
        [Test]
        public async Task PagedRead_WithUnconfiguredLooseMock_ReturnsCorrectDataAndTotalItems()
        {
            var repository = new Mock<IReadOnlyRepository<TestDocument>>();
            repository.Setup(r => r.GetAll()).Returns(Documents().AsQueryable());

            var service = new ReadOnlyService<TestDocument>(repository.Object);

            var response = await service.GetAllAsync(new QueryParameters { Page = 2, PageSize = 2 });

            Assert.Multiple(() =>
            {
                Assert.That(response.Data.Select(e => e.Id), Is.EqualTo(new[] { "3", "4" }));
                Assert.That(response.Metadata.TotalItems, Is.EqualTo(5), "an unconfigured double must not report 0");
                Assert.That(response.Metadata.Page, Is.EqualTo(2));
                Assert.That(response.Metadata.PageSize, Is.EqualTo(2));
                Assert.That(response.Metadata.TotalPages, Is.EqualTo(3));
            });
        }

        [Test]
        public async Task UserEntityPagedRead_WithUnconfiguredLooseMock_ReturnsCorrectDataAndTotalItems()
        {
            var repository = new Mock<IReadOnlyRepository<TestUserEntity>>();
            repository.Setup(r => r.GetAll()).Returns(UserEntities().AsQueryable());

            var service = new UserEntityReadOnlyService<TestUserEntity>(
                repository.Object, UserIdProvider().Object);

            var response = await service.GetAllAsync(new QueryParameters { Page = 2, PageSize = 2 });

            Assert.Multiple(() =>
            {
                Assert.That(response.Data.Select(e => e.Id), Is.EqualTo(new[] { "3", "4" }));
                Assert.That(response.Metadata.TotalItems, Is.EqualTo(5), "an unconfigured double must not report 0");
                Assert.That(response.Metadata.Page, Is.EqualTo(2));
                Assert.That(response.Metadata.PageSize, Is.EqualTo(2));
                Assert.That(response.Metadata.TotalPages, Is.EqualTo(3));
            });
        }

        // ---------- (3) the async path is used when it is available ----------

        // The stub returns a count and a page that the queryable could not have produced, so the
        // assertions can only pass if the service consumed the async members. The execution counters
        // then prove no synchronous Count()/ToList() ran behind them.
        [Test]
        public async Task PagedRead_WithAsyncCapableRepository_ConsumesAsyncMembersAndNeverExecutesTheQueryable()
        {
            var entities = Entities();
            var repository = new StubAsyncRepository<TestEntity>(entities, stubCount: 42, stubPage: new[] { entities[4] });
            var service = new ReadOnlyService<TestEntity>(repository);

            var response = await service.GetAllAsync(new QueryParameters { Page = 1, PageSize = 2 });

            Assert.Multiple(() =>
            {
                Assert.That(response.Metadata.TotalItems, Is.EqualTo(42), "TotalItems must come from TryCountAsync");
                Assert.That(response.Data.Select(e => e.Id), Is.EqualTo(new[] { "5" }), "Data must come from TryMaterializeAsync");
                Assert.That(repository.TryCountCallCount, Is.EqualTo(1));
                Assert.That(repository.TryMaterializeCallCount, Is.EqualTo(1));
                Assert.That(repository.Tracker!.ExecuteCount, Is.EqualTo(0), "the queryable must not be counted synchronously");
                Assert.That(repository.Tracker!.EnumerateCount, Is.EqualTo(0), "the queryable must not be materialized synchronously");
            });
        }

        [Test]
        public async Task UserEntityPagedRead_WithAsyncCapableRepository_ConsumesAsyncMembers()
        {
            var entities = UserEntities();
            var repository = new StubAsyncRepository<TestUserEntity>(entities, stubCount: 42, stubPage: new[] { entities[4] });
            var service = new UserEntityReadOnlyService<TestUserEntity>(repository, UserIdProvider().Object);

            var response = await service.GetAllAsync(new QueryParameters { Page = 1, PageSize = 2 });

            Assert.Multiple(() =>
            {
                Assert.That(response.Metadata.TotalItems, Is.EqualTo(42));
                Assert.That(response.Data.Select(e => e.Id), Is.EqualTo(new[] { "5" }));
                Assert.That(repository.Tracker!.ExecuteCount, Is.EqualTo(0));
                Assert.That(repository.Tracker!.EnumerateCount, Is.EqualTo(0));
            });
        }

        // ---------- (7) no Task.FromResult over already-completed work ----------

        // Asserted behaviourally rather than by inspecting the method body: while the repository has not
        // completed its count, the service must not have produced a response.
        [Test]
        public async Task PagedRead_DoesNotCompleteUntilTheRepositoryAsyncMembersComplete()
        {
            var entities = Entities();
            var repository = new DeferredRepository<TestEntity>(entities);
            var service = new ReadOnlyService<TestEntity>(repository);

            var pending = service.GetAllAsync(new QueryParameters { Page = 1, PageSize = 2 });

            Assert.That(pending.IsCompleted, Is.False, "the paged read returned before the repository count completed");

            repository.CompleteCount(5);
            await Task.Delay(50);

            Assert.That(pending.IsCompleted, Is.False, "the paged read returned before the repository materialization completed");

            repository.CompleteMaterialize(entities.Take(2));

            var response = await pending;

            Assert.Multiple(() =>
            {
                Assert.That(response.Data.Select(e => e.Id), Is.EqualTo(new[] { "1", "2" }));
                Assert.That(response.Metadata.TotalItems, Is.EqualTo(5));
            });
        }

        // ---------- (4) explicit degradation through the null sentinel ----------

        [Test]
        public async Task PagedRead_WithNullSentinelRepository_FallsBackToTheSynchronousPath()
        {
            var repository = new NullSentinelRepository<TestEntity>(Entities());
            var service = new ReadOnlyService<TestEntity>(repository);

            var response = await service.GetAllAsync(new QueryParameters { Page = 2, PageSize = 2 });

            Assert.Multiple(() =>
            {
                Assert.That(response.Data.Select(e => e.Id), Is.EqualTo(new[] { "3", "4" }));
                Assert.That(response.Metadata.TotalItems, Is.EqualTo(5));
                Assert.That(response.Metadata.TotalPages, Is.EqualTo(3));
                Assert.That(repository.TryCountCallCount, Is.EqualTo(1), "the async member must still be offered the query");
                Assert.That(repository.TryMaterializeCallCount, Is.EqualTo(1));
            });
        }

        // A repository double that hands back a null Task instead of a completed one must not produce a
        // NullReferenceException on the paged path.
        [Test]
        public async Task PagedRead_WithRepositoryReturningNullTask_FallsBackToTheSynchronousPath()
        {
            var repository = new NullTaskRepository<TestEntity>(Entities());
            var service = new ReadOnlyService<TestEntity>(repository);

            var response = await service.GetAllAsync(new QueryParameters { Page = 1, PageSize = 3 });

            Assert.Multiple(() =>
            {
                Assert.That(response.Data.Select(e => e.Id), Is.EqualTo(new[] { "1", "2", "3" }));
                Assert.That(response.Metadata.TotalItems, Is.EqualTo(5));
            });
        }

        // ---------- (5) a queryable the provider cannot await ----------

        // A custom authorizer can hand back an in-memory queryable that no provider can execute
        // asynchronously. That used to be the realistic route to a 500; the guard must degrade instead.
        [Test]
        public async Task UserEntityPagedRead_WithNonProviderBackedQueryableFromAuthorizer_ReturnsResults()
        {
            var entities = UserEntities();
            var repository = new GuardedFakeRepository<TestUserEntity>(entities);

            var authorizer = new Mock<IAuthorizer<TestUserEntity>>();
            authorizer
                .Setup(a => a.ApplyAuthorizationFilter(It.IsAny<IQueryable<TestUserEntity>>()))
                .ReturnsAsync(entities.Where(e => e.OwnerId == CurrentUserId).ToList().AsQueryable());

            var service = new UserEntityReadOnlyService<TestUserEntity>(
                repository, UserIdProvider().Object, authorizer.Object);

            var response = await service.GetAllAsync(new QueryParameters { Page = 1, PageSize = 10 });

            Assert.Multiple(() =>
            {
                Assert.That(response.Data.Select(e => e.Id), Is.EqualTo(new[] { "1", "3" }));
                Assert.That(response.Metadata.TotalItems, Is.EqualTo(2));
                Assert.That(repository.DegradedCallCount, Is.EqualTo(2), "the guard must reject the re-composed queryable");
                Assert.That(repository.AsyncCallCount, Is.EqualTo(0));
            });
        }

        // ---------- security: authorization composes before the count ----------

        [Test]
        public async Task UserEntityPagedRead_AppliesAuthorizationFilterBeforeCounting()
        {
            var entities = UserEntities();
            var callLog = new List<string>();
            var repository = new GuardedFakeRepository<TestUserEntity>(entities, callLog);

            var authorizer = new Mock<IAuthorizer<TestUserEntity>>();
            authorizer
                .Setup(a => a.ApplyAuthorizationFilter(It.IsAny<IQueryable<TestUserEntity>>()))
                .ReturnsAsync((IQueryable<TestUserEntity> query) =>
                {
                    callLog.Add("authorize");
                    return query.Where(e => e.OwnerId == CurrentUserId);
                });

            var service = new UserEntityReadOnlyService<TestUserEntity>(
                repository, UserIdProvider().Object, authorizer.Object);

            var response = await service.GetAllAsync(new QueryParameters { Page = 1, PageSize = 10 });

            Assert.Multiple(() =>
            {
                Assert.That(callLog, Is.EqualTo(new[] { "authorize", "count", "materialize" }));
                Assert.That(response.Metadata.TotalItems, Is.EqualTo(2), "the count must see the authorized queryable only");
                Assert.That(response.Data.Select(e => e.Id), Is.EqualTo(new[] { "1", "3" }));
                Assert.That(repository.AsyncCallCount, Is.EqualTo(2), "composing a Where must not break the provider guard");
            });
        }

        // ---------- (6) semantic parity across the async and synchronous paths ----------

        // The same dataset and QueryParameters must produce identical Data and Metadata whichever path
        // the repository takes, since the expression tree handed to the provider is built by the same code.
        [TestCase(null, null, null, 1, 2)]
        [TestCase("widget", null, null, 1, 2)]
        [TestCase("widget", null, "[{\"property\":\"Name\",\"order\":\"desc\"}]", 1, 2)]
        [TestCase(null, "[{\"property\":\"Description\",\"value\":\"th\",\"operation\":\"contains\"}]", null, 1, 10)]
        [TestCase(null, null, "[{\"property\":\"Name\",\"order\":\"asc\"}]", 2, 2)]
        [TestCase("widget", null, "[{\"property\":\"Name\",\"order\":\"asc\"}]", 2, 1)]
        public async Task PagedRead_AsyncPathMatchesSynchronousPath(
            string? searchTerm, string? filter, string? sort, int page, int pageSize)
        {
            var parameters = new QueryParameters
            {
                SearchTerm = searchTerm,
                Filter = filter,
                Sort = sort,
                Page = page,
                PageSize = pageSize
            };

            var asyncService = new ReadOnlyService<TestEntity>(new GuardedFakeRepository<TestEntity>(Entities()));
            var syncService = new ReadOnlyService<TestEntity>(new NullSentinelRepository<TestEntity>(Entities()));

            var asyncResponse = await asyncService.GetAllAsync(parameters);
            var syncResponse = await syncService.GetAllAsync(parameters);

            Assert.Multiple(() =>
            {
                Assert.That(asyncResponse.Data.Select(e => e.Id), Is.EqualTo(syncResponse.Data.Select(e => e.Id)));
                Assert.That(asyncResponse.Metadata.Page, Is.EqualTo(syncResponse.Metadata.Page));
                Assert.That(asyncResponse.Metadata.PageSize, Is.EqualTo(syncResponse.Metadata.PageSize));
                Assert.That(asyncResponse.Metadata.TotalItems, Is.EqualTo(syncResponse.Metadata.TotalItems));
                Assert.That(asyncResponse.Metadata.TotalPages, Is.EqualTo(syncResponse.Metadata.TotalPages));
            });
        }

        // TotalItems is taken before paging, so it must not shrink to the size of the page.
        [Test]
        public async Task PagedRead_CountsBeforePaging()
        {
            var repository = new GuardedFakeRepository<TestEntity>(Entities());
            var service = new ReadOnlyService<TestEntity>(repository);

            var response = await service.GetAllAsync(new QueryParameters { Page = 3, PageSize = 2 });

            Assert.Multiple(() =>
            {
                Assert.That(response.Data.Select(e => e.Id), Is.EqualTo(new[] { "5" }));
                Assert.That(response.Metadata.TotalItems, Is.EqualTo(5));
                Assert.That(response.Metadata.TotalPages, Is.EqualTo(3));
            });
        }
    }
}
