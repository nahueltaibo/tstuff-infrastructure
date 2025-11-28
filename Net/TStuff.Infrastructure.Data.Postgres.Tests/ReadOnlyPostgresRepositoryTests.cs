using TStuff.Infrastructure.Data.Postgres.Repositories;
using TStuff.Application.Abstractions.Services;
using TStuff.Application.Services;
using TStuff.Application.Abstractions.Data.Repositories;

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
