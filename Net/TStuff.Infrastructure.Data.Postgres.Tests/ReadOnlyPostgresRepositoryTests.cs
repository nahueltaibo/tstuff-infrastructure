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
        public async Task PostProcessQueryResults_DecryptsEncryptedFields_AfterQueryMaterialization()
        {
            // Arrange - Use seed repository to store encrypted data
            var sensitiveData1 = "SuperSecretPassword123";
            var sensitiveData2 = "AnotherSecretValue456";
            var entities = new List<TestEntity>
            {
                new TestEntity { Name = "Entity 1", SensitiveData = sensitiveData1 },
                new TestEntity { Name = "Entity 2", SensitiveData = sensitiveData2 }
            };
            
            await _seedRepository.AddRangeAsync(entities);

            // Act - Use GetAll() with LINQ query and materialize results
            var query = _repository.GetAll().Where(e => e.Name.StartsWith("Entity"));
            var results = query.ToList();
            
            // At this point, the encrypted fields contain encrypted data from the database
            // Call PostProcessQueryResults to decrypt them
            _repository.PostProcessQueryResults(results);

            // Assert - Verify decryption was performed correctly
            Assert.That(results.Count, Is.EqualTo(2));
            
            var result1 = results.First(e => e.Name == "Entity 1");
            var result2 = results.First(e => e.Name == "Entity 2");
            
            Assert.That(result1.SensitiveData, Is.EqualTo(sensitiveData1));
            Assert.That(result2.SensitiveData, Is.EqualTo(sensitiveData2));
        }

        [Test]
        public async Task PostProcessQueryResults_HandlesEmptyCollection()
        {
            // Arrange - No data in database

            // Act - Get empty results and call PostProcessQueryResults
            var results = _repository.GetAll().ToList();
            _repository.PostProcessQueryResults(results);

            // Assert - Should not throw and results should be empty
            Assert.That(results, Is.Empty);
        }
    }
}
