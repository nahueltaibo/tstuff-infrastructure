using Microsoft.EntityFrameworkCore.Query;
using TStuff.Infrastructure.Data.Postgres.Repositories;
using TStuff.Application.Abstractions.Services;
using TStuff.Application.Extensions;
using TStuff.Application.Services;
using TStuff.Application.Abstractions.Data.Repositories;
using TStuff.Domain.Queries;

namespace TStuff.Infrastructure.Data.Postgres.Tests
{
    [TestFixture]
    public class ReadOnlyPostgresRepositoryTests : PostgresDbIntegrationTests
    {
        private TestDbContext _context = null!;
        private IReadOnlyRepository<TestEntity> _repository = null!;
        private PostgresRepository<TestEntity> _seedRepository = null!;  // For seeding test data with proper encryption
        private IEncryptionService _encryptionService = null!;
        private const string TestEncryptionKey = "TestKey123!@#";

        [SetUp]
        public void Setup()
        {
            _context = CreateDbContext();
            _encryptionService = new AesEncryptionService(TestEncryptionKey);
            _repository = new ReadOnlyPostgresRepository<TestEntity>(_context, _encryptionService);
            _seedRepository = new PostgresRepository<TestEntity>(_context, _encryptionService);
        }

        [TearDown]
        public void Teardown()
        {
            // Remove all entries from the table
            _context.TestEntities.RemoveRange(_context.TestEntities);
            _context.SaveChanges();
            _context.Dispose();
        }

        [Test]
        public void GetAll_ReturnsAllEntities()
        {
            // Arrange
            var entities = new List<TestEntity>
            {
                new TestEntity { Name = "Entity 1", SensitiveData = "Secret1" },
                new TestEntity { Name = "Entity 2", SensitiveData = "Secret2" },
                new TestEntity { Name = "Entity 3", SensitiveData = "Secret3" }
            };
            
            _context.Set<TestEntity>().AddRange(entities);
            _context.SaveChanges();

            // Act
            var result = _repository.GetAll().ToList();

            // Assert
            Assert.That(result.Count, Is.EqualTo(entities.Count));
            Assert.That(result.All(e => entities.Any(ee => ee.Name == e.Name)), Is.True);
        }

        [Test]
        public async Task GetByIdAsync_ReturnsEntity_IfExists()
        {
            // Arrange - Use seed repository to properly encrypt data
            var entity = new TestEntity { Name = "Entity 1", SensitiveData = "Secret1" };
            await _seedRepository.AddAsync(entity);

            // Act
            var result = await _repository.GetByIdAsync(entity.Id!);

            // Assert
            Assert.That(result, Is.Not.Null);
            Assert.That(result!.Id, Is.EqualTo(entity.Id));
            Assert.That(result.Name, Is.EqualTo(entity.Name));
        }

        [Test]
        public async Task GetByIdAsync_ReturnsNull_IfNotExists()
        {
            // Act
            var result = await _repository.GetByIdAsync("00000000-0000-0000-0000-000000000000");

            // Assert
            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task GetByIdsAsync_ReturnsEntities_IfExists()
        {
            // Arrange - Use seed repository to properly encrypt data
            var entities = new List<TestEntity>
            {
                new TestEntity { Name = "Entity 1", SensitiveData = "Secret1" },
                new TestEntity { Name = "Entity 2", SensitiveData = "Secret2" },
                new TestEntity { Name = "Entity 3", SensitiveData = "Secret3" }
            };
            
            await _seedRepository.AddRangeAsync(entities);

            var ids = entities.Select(e => e.Id!).ToList();

            // Act
            var result = await _repository.GetByIdsAsync(ids);

            // Assert
            Assert.That(result.Count(), Is.EqualTo(entities.Count));
            Assert.That(result.All(e => entities.Any(ee => ee.Id == e.Id && ee.Name == e.Name)), Is.True);
        }

        [Test]
        public async Task GetByIdsAsync_ReturnsEmpty_IfNoneExists()
        {
            // Arrange
            var ids = new List<string> 
            { 
                "00000000-0000-0000-0000-000000000001",
                "00000000-0000-0000-0000-000000000002" 
            };

            // Act
            var result = await _repository.GetByIdsAsync(ids);

            // Assert
            Assert.That(result, Is.Empty);
        }

        // ---------- async materialization contract ----------

        private void SeedForQueryPipeline()
        {
            _context.Set<TestEntity>().AddRange(new List<TestEntity>
            {
                new TestEntity { Name = "Alpha widget", Description = "first", SensitiveData = "s1" },
                new TestEntity { Name = "Beta gadget", Description = "second", SensitiveData = "s2" },
                new TestEntity { Name = "Gamma widget", Description = "third", SensitiveData = "s3" },
                new TestEntity { Name = "Delta gizmo", Description = "fourth", SensitiveData = "s4" },
                new TestEntity { Name = "Epsilon widget", Description = "fifth", SensitiveData = "s5" }
            });
            _context.SaveChanges();
        }

        /// <summary>
        /// Composes exactly what the service layer composes, so the assertions are about the shape the
        /// repository actually receives rather than a bare <c>GetAll()</c>.
        /// </summary>
        private IQueryable<TestEntity> ComposedPipeline() => _repository
            .GetAll()
            .ApplySearchTerm("widget")
            .ApplyFiltering(new List<Filter>())
            .ApplySorting(new List<Sort> { new Sort { Property = "Name", Order = "asc" } });

        // The guard the repository uses must still hold after the whole pipeline has composed, otherwise
        // every paged read would silently degrade to the blocking path.
        [Test]
        public void ComposedPipeline_StaysBackedByEfCoreAsyncInfrastructure()
        {
            var query = ComposedPipeline().ApplyPaging(1, 2);

            Assert.Multiple(() =>
            {
                Assert.That(query, Is.InstanceOf<IAsyncEnumerable<TestEntity>>(), "ToListAsync requires IAsyncEnumerable");
                Assert.That(query.Provider, Is.InstanceOf<IAsyncQueryProvider>(), "CountAsync requires IAsyncQueryProvider");
            });
        }

        [Test]
        public async Task TryCountAsync_OverProviderPipeline_MatchesTheSynchronousCount()
        {
            SeedForQueryPipeline();
            var query = ComposedPipeline();

            var expected = query.Count();
            var actual = await _repository.TryCountAsync(query);

            Assert.Multiple(() =>
            {
                Assert.That(actual, Is.Not.Null, "a provider-backed pipeline must not degrade to the null sentinel; this does not by itself prove the override ran, which the degradation tests pin");
                Assert.That(actual, Is.EqualTo(expected));
                Assert.That(expected, Is.EqualTo(3));
            });
        }

        [Test]
        public async Task TryMaterializeAsync_OverProviderPipeline_MatchesTheSynchronousResult()
        {
            SeedForQueryPipeline();
            var query = ComposedPipeline().ApplyPaging(2, 2);

            var expected = query.ToList();
            var actual = await _repository.TryMaterializeAsync(query);

            Assert.Multiple(() =>
            {
                Assert.That(actual, Is.Not.Null, "a provider-backed pipeline must not degrade to the null sentinel; this does not by itself prove the override ran, which the degradation tests pin");
                Assert.That(actual!.Select(e => e.Id), Is.EqualTo(expected.Select(e => e.Id)));
                Assert.That(actual!.Select(e => e.Name), Is.EqualTo(new[] { "Gamma widget" }));
            });
        }

        // Degradation is a pure type test evaluated before any connection is used. A null here also
        // proves the repository overrides the default interface implementation rather than inheriting
        // it — the default would have returned 0 and an empty list instead of the sentinel.
        [Test]
        public async Task TryCountAsync_OverNonProviderBackedQueryable_ReturnsTheNullSentinel()
        {
            var foreign = new List<TestEntity>
            {
                new TestEntity { Name = "in memory", SensitiveData = "s" }
            }.AsQueryable();

            Assert.That(await _repository.TryCountAsync(foreign), Is.Null);
        }

        [Test]
        public async Task TryMaterializeAsync_OverNonProviderBackedQueryable_ReturnsTheNullSentinel()
        {
            var foreign = new List<TestEntity>
            {
                new TestEntity { Name = "in memory", SensitiveData = "s" }
            }.AsQueryable();

            Assert.That(await _repository.TryMaterializeAsync(foreign), Is.Null);
        }

        // Most consumers inject IRepository<E>, and PostgresRepository re-declares that interface. Re-declaring
        // an interface re-maps its members, so this pins that the mapping still lands on the inherited
        // override rather than reverting to the synchronous default interface implementation.
        [Test]
        public async Task WriteRepository_InheritsTheAsyncOverrides()
        {
            IReadOnlyRepository<TestEntity> writeRepository = _seedRepository;
            var foreign = new List<TestEntity>
            {
                new TestEntity { Name = "in memory", SensitiveData = "s" }
            }.AsQueryable();

            var count = await writeRepository.TryCountAsync(foreign);
            var materialized = await writeRepository.TryMaterializeAsync(foreign);

            Assert.Multiple(() =>
            {
                Assert.That(count, Is.Null);
                Assert.That(materialized, Is.Null);
            });
        }

        [Test]
        public async Task PostProcessQueryResults_DecryptsEncryptedFields()
        {
            // Arrange - Add entities directly through context to simulate encrypted storage
            var originalSecret = "MySecretData";
            var entity = new TestEntity { Name = "Entity with encrypted data", SensitiveData = originalSecret };
            
            // Use seed repository to add entity (encrypts the data)
            await _seedRepository.AddAsync(entity);
            var entityId = entity.Id!;
            
            // Dispose and recreate to clear any cached decrypted data
            _context.Dispose();
            _context = CreateDbContext();
            var readOnlyRepository = new ReadOnlyPostgresRepository<TestEntity>(_context, _encryptionService);

            // Act - Use GetAll() which doesn't automatically decrypt, then call PostProcessQueryResults
            var results = readOnlyRepository.GetAll().Where(e => e.Id == entityId).ToList();
            
            // Before post-processing, data should be encrypted (different from original)
            Assert.That(results[0].SensitiveData, Is.Not.EqualTo(originalSecret), 
                "SensitiveData should be encrypted before post-processing");
            
            // Post-process to decrypt
            readOnlyRepository.PostProcessQueryResults(results);

            // Assert - After post-processing, data should be decrypted
            Assert.That(results[0].SensitiveData, Is.EqualTo(originalSecret),
                "SensitiveData should be decrypted after post-processing");
        }

        [Test]
        public async Task PostProcessQueryResults_HandlesMultipleEntities()
        {
            // Arrange
            var entities = new List<TestEntity>
            {
                new TestEntity { Name = "Entity 1", SensitiveData = "Secret1" },
                new TestEntity { Name = "Entity 2", SensitiveData = "Secret2" },
                new TestEntity { Name = "Entity 3", SensitiveData = "Secret3" }
            };
            
            await _seedRepository.AddRangeAsync(entities);
            var entityIds = entities.Select(e => e.Id!).ToList();
            
            // Dispose and recreate to clear any cached decrypted data
            _context.Dispose();
            _context = CreateDbContext();
            var readOnlyRepository = new ReadOnlyPostgresRepository<TestEntity>(_context, _encryptionService);

            // Act - Use GetAll() and then post-process
            var results = readOnlyRepository.GetAll().Where(e => entityIds.Contains(e.Id!)).ToList();
            
            // Post-process to decrypt
            readOnlyRepository.PostProcessQueryResults(results);

            // Assert - All entities should be decrypted with correct values
            Assert.That(results.Count, Is.EqualTo(3));
            Assert.That(results.Any(r => r.SensitiveData == "Secret1"), Is.True);
            Assert.That(results.Any(r => r.SensitiveData == "Secret2"), Is.True);
            Assert.That(results.Any(r => r.SensitiveData == "Secret3"), Is.True);
        }
    }
}
