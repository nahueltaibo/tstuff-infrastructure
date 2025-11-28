using TStuff.Infrastructure.Data.Postgres.Repositories;
using TStuff.Application.Abstractions.Services;
using TStuff.Application.Services;
using TStuff.Application.Abstractions.Data.Repositories;

namespace TStuff.Infrastructure.Data.Postgres.Tests
{
    [TestFixture]
    public class PostgresRepositoryTests : PostgresDbIntegrationTests
    {
        private TestDbContext _context = null!;
        private IRepository<TestEntity> _repository = null!;
        private IEncryptionService _encryptionService = null!;
        private const string TestEncryptionKey = "TestKey123!@#";

        [SetUp]
        public void Setup()
        {
            _context = CreateDbContext();
            _encryptionService = new AesEncryptionService(TestEncryptionKey);
            _repository = new PostgresRepository<TestEntity>(_context, _encryptionService);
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
        public void Add_AddsEntityToTable()
        {
            // Arrange
            var entity = new TestEntity { Name = "Entity 1", SensitiveData = "Secret1" };

            // Act
            _repository.Add(entity);

            // Assert
            var result = _context.Set<TestEntity>().ToList();
            Assert.That(result.Count, Is.EqualTo(1));
            Assert.That(result[0].Name, Is.EqualTo(entity.Name));
            Assert.That(result[0].Id, Is.Not.Null);
            Assert.That(result[0].Id, Is.Not.Empty);
        }

        [Test]
        public void Add_SetsCreatedOnAndUpdatedOnProperties()
        {
            // Arrange
            var entity = new TestEntity { Name = "Entity 1", SensitiveData = "Secret1" };

            // Act
            _repository.Add(entity);

            // Assert
            var result = _context.Set<TestEntity>().First();
            Assert.That(result.CreatedOn, Is.Not.Null);
            Assert.That(result.UpdatedOn, Is.Not.Null);
            Assert.That(result.CreatedOn, Is.EqualTo(result.UpdatedOn).Within(TimeSpan.FromSeconds(1)));
        }

        [Test]
        public async Task AddAsync_AddsEntityToTable()
        {
            // Arrange
            var entity = new TestEntity { Name = "Entity 1", SensitiveData = "Secret1" };

            // Act
            await _repository.AddAsync(entity);

            // Assert
            var result = _context.Set<TestEntity>().ToList();
            Assert.That(result.Count, Is.EqualTo(1));
            Assert.That(result[0].Name, Is.EqualTo(entity.Name));
        }

        [Test]
        public async Task AddAsync_SetsCreatedOnAndUpdatedOnProperties()
        {
            // Arrange
            var entity = new TestEntity { Name = "Entity 1", SensitiveData = "Secret1" };

            // Act
            await _repository.AddAsync(entity);

            // Assert
            var result = _context.Set<TestEntity>().First();
            Assert.That(result.CreatedOn, Is.Not.Null);
            Assert.That(result.UpdatedOn, Is.Not.Null);
            Assert.That(result.CreatedOn, Is.EqualTo(result.UpdatedOn).Within(TimeSpan.FromSeconds(1)));
        }

        [Test]
        public void AddRange_AddsEntitiesToTable()
        {
            // Arrange
            var entities = new List<TestEntity>
            {
                new TestEntity { Name = "Entity 1", SensitiveData = "Secret1" },
                new TestEntity { Name = "Entity 2", SensitiveData = "Secret2" },
                new TestEntity { Name = "Entity 3", SensitiveData = "Secret3" }
            };

            // Act
            _repository.AddRange(entities);

            // Assert
            var result = _context.Set<TestEntity>().ToList();
            Assert.That(result.Count, Is.EqualTo(entities.Count));
            Assert.That(result.All(e => entities.Any(ee => ee.Name == e.Name)), Is.True);
        }

        [Test]
        public async Task AddRangeAsync_AddsEntitiesToTable()
        {
            // Arrange
            var entities = new List<TestEntity>
            {
                new TestEntity { Name = "Entity 1", SensitiveData = "Secret1" },
                new TestEntity { Name = "Entity 2", SensitiveData = "Secret2" },
                new TestEntity { Name = "Entity 3", SensitiveData = "Secret3" }
            };

            // Act
            await _repository.AddRangeAsync(entities);

            // Assert
            var result = _context.Set<TestEntity>().ToList();
            Assert.That(result.Count, Is.EqualTo(entities.Count));
            Assert.That(result.All(e => entities.Any(ee => ee.Name == e.Name)), Is.True);
        }

        [Test]
        public void Delete_RemovesEntityFromTable()
        {
            // Arrange
            var entity = new TestEntity { Name = "Entity 1", SensitiveData = "Secret1" };
            _context.Set<TestEntity>().Add(entity);
            _context.SaveChanges();

            // Act
            _repository.Delete(entity);

            // Assert
            var result = _context.Set<TestEntity>().ToList();
            Assert.That(result, Is.Empty);
        }

        [Test]
        public async Task DeleteAsync_RemovesEntityFromTable()
        {
            // Arrange
            var entity = new TestEntity { Name = "Entity 1", SensitiveData = "Secret1" };
            _context.Set<TestEntity>().Add(entity);
            _context.SaveChanges();

            // Act
            await _repository.DeleteAsync(entity);

            // Assert
            var result = _context.Set<TestEntity>().ToList();
            Assert.That(result, Is.Empty);
        }

        [Test]
        public async Task DeleteRangeAsync_RemovesEntitiesFromTable()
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
            await _repository.DeleteRangeAsync(entities);

            // Assert
            var result = _context.Set<TestEntity>().ToList();
            Assert.That(result, Is.Empty);
        }

        [Test]
        public void Update_UpdatesEntityInTable()
        {
            // Arrange
            var entity = new TestEntity { Name = "Entity 1", SensitiveData = "Secret1" };
            _context.Set<TestEntity>().Add(entity);
            _context.SaveChanges();

            entity.Name = "Updated Entity";

            // Act
            _repository.Update(entity);

            // Assert
            var result = _context.Set<TestEntity>().First();
            Assert.That(result.Name, Is.EqualTo("Updated Entity"));
        }

        [Test]
        public async Task UpdateAsync_UpdatesEntityInTable()
        {
            // Arrange
            var entity = new TestEntity { Name = "Entity 1", SensitiveData = "Secret1" };
            _context.Set<TestEntity>().Add(entity);
            _context.SaveChanges();

            entity.Name = "Updated Entity";

            // Act
            await _repository.UpdateAsync(entity);

            // Assert
            var result = _context.Set<TestEntity>().First();
            Assert.That(result.Name, Is.EqualTo("Updated Entity"));
        }

        [Test]
        public void UpdateRange_UpdatesEntitiesInTable()
        {
            // Arrange
            var entities = new List<TestEntity>
            {
                new TestEntity { Name = "Entity 1", SensitiveData = "Secret1" },
                new TestEntity { Name = "Entity 2", SensitiveData = "Secret2" }
            };
            _context.Set<TestEntity>().AddRange(entities);
            _context.SaveChanges();

            entities[0].Name = "Updated 1";
            entities[1].Name = "Updated 2";

            // Act
            _repository.UpdateRange(entities);

            // Assert
            var result = _context.Set<TestEntity>().ToList();
            Assert.That(result.Count, Is.EqualTo(2));
            Assert.That(result.Any(e => e.Name == "Updated 1"), Is.True);
            Assert.That(result.Any(e => e.Name == "Updated 2"), Is.True);
        }

        [Test]
        public async Task UpdateRangeAsync_UpdatesEntitiesInTable()
        {
            // Arrange
            var entities = new List<TestEntity>
            {
                new TestEntity { Name = "Entity 1", SensitiveData = "Secret1" },
                new TestEntity { Name = "Entity 2", SensitiveData = "Secret2" }
            };
            _context.Set<TestEntity>().AddRange(entities);
            _context.SaveChanges();

            entities[0].Name = "Updated 1";
            entities[1].Name = "Updated 2";

            // Act
            await _repository.UpdateRangeAsync(entities);

            // Assert
            var result = _context.Set<TestEntity>().ToList();
            Assert.That(result.Count, Is.EqualTo(2));
            Assert.That(result.Any(e => e.Name == "Updated 1"), Is.True);
            Assert.That(result.Any(e => e.Name == "Updated 2"), Is.True);
        }

        [Test]
        public async Task UpsertAsync_InsertsNewEntity()
        {
            // Arrange
            var entity = new TestEntity { Name = "New Entity", SensitiveData = "Secret" };

            // Act
            await _repository.UpsertAsync(entity);

            // Assert
            var result = _context.Set<TestEntity>().ToList();
            Assert.That(result.Count, Is.EqualTo(1));
            Assert.That(result[0].Name, Is.EqualTo("New Entity"));
        }

        [Test]
        public async Task UpsertAsync_UpdatesExistingEntity()
        {
            // Arrange
            var entity = new TestEntity { Name = "Entity 1", SensitiveData = "Secret1" };
            _context.Set<TestEntity>().Add(entity);
            _context.SaveChanges();

            entity.Name = "Updated Entity";

            // Act
            await _repository.UpsertAsync(entity);

            // Assert
            var result = _context.Set<TestEntity>().ToList();
            Assert.That(result.Count, Is.EqualTo(1));
            Assert.That(result[0].Name, Is.EqualTo("Updated Entity"));
        }
    }
}
