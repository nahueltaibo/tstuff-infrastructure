using Microsoft.EntityFrameworkCore;
using TStuff.Application.Abstractions.Data.Repositories;
using TStuff.Application.Services;
using TStuff.Infrastructure.Data.Postgres.Repositories;

namespace TStuff.Infrastructure.Data.Postgres.Tests
{
    /// <summary>
    /// The DbContext is scoped and shared by every repository in a request, so a write through one
    /// repository must not disturb what another one has pending. The range updates used to call
    /// ChangeTracker.Clear(), which silently discarded everyone else's unsaved work.
    /// </summary>
    [TestFixture]
    public class ChangeTrackerIsolationTests : PostgresDbIntegrationTests
    {
        private TestDbContext _context = null!;
        private IRepository<TestEntity> _repository = null!;

        [SetUp]
        public void Setup()
        {
            _context = CreateDbContext();

            // TestEntity carries an [Encrypted] property, so the repository requires an encryption service.
            _repository = new PostgresRepository<TestEntity>(
                _context,
                new AesEncryptionService("TestKey123!@#"));
        }

        [TearDown]
        public void Teardown()
        {
            _context.TestEntities.RemoveRange(_context.TestEntities);
            _context.SaveChanges();
            _context.Dispose();
        }

        [Test]
        public async Task UpdateRangeAsync_KeepsUnrelatedPendingChanges()
        {
            var untouched = new TestEntity { Name = "Untouched" };
            var target = new TestEntity { Name = "Target" };
            await _repository.AddRangeAsync(new[] { untouched, target });

            // Something else in the same unit of work has an unsaved edit in flight.
            var pending = _context.TestEntities.Single(e => e.Id == untouched.Id);
            pending.NotQuickSearchable = "pending edit";

            target.Name = "Target updated";
            await _repository.UpdateRangeAsync(new[] { target });

            await _context.SaveChangesAsync();

            using var verification = CreateDbContext();
            var reloaded = verification.TestEntities.Single(e => e.Id == untouched.Id);
            Assert.That(reloaded.NotQuickSearchable, Is.EqualTo("pending edit"));
        }

        [Test]
        public void UpdateRange_KeepsUnrelatedPendingChanges()
        {
            var untouched = new TestEntity { Name = "Untouched" };
            var target = new TestEntity { Name = "Target" };
            _repository.AddRange(new[] { untouched, target });

            var pending = _context.TestEntities.Single(e => e.Id == untouched.Id);
            pending.NotQuickSearchable = "pending edit";

            target.Name = "Target updated";
            _repository.UpdateRange(new[] { target });

            _context.SaveChanges();

            using var verification = CreateDbContext();
            var reloaded = verification.TestEntities.Single(e => e.Id == untouched.Id);
            Assert.That(reloaded.NotQuickSearchable, Is.EqualTo("pending edit"));
        }

        /// <summary>
        /// The case ChangeTracker.Clear() was originally introduced to work around: updating a detached
        /// instance whose key is already tracked. It must still not throw.
        /// </summary>
        [Test]
        public async Task UpdateRangeAsync_WhenAnotherInstanceOfTheSameKeyIsTracked_Succeeds()
        {
            var entity = new TestEntity { Name = "Original" };
            await _repository.AddAsync(entity);

            // Force a tracked instance, then update from a separate detached one with the same key.
            _context.TestEntities.Single(e => e.Id == entity.Id);

            var detached = new TestEntity { Id = entity.Id, Name = "Updated" };
            await _repository.UpdateRangeAsync(new[] { detached });

            using var verification = CreateDbContext();
            var reloaded = verification.TestEntities.Single(e => e.Id == entity.Id);
            Assert.That(reloaded.Name, Is.EqualTo("Updated"));
        }

        [Test]
        public async Task UpdateAsync_WhenAnotherInstanceOfTheSameKeyIsTracked_Succeeds()
        {
            var entity = new TestEntity { Name = "Original" };
            await _repository.AddAsync(entity);

            _context.TestEntities.Single(e => e.Id == entity.Id);

            var detached = new TestEntity { Id = entity.Id, Name = "Updated" };
            await _repository.UpdateAsync(detached);

            using var verification = CreateDbContext();
            var reloaded = verification.TestEntities.Single(e => e.Id == entity.Id);
            Assert.That(reloaded.Name, Is.EqualTo("Updated"));
        }
    }
}
