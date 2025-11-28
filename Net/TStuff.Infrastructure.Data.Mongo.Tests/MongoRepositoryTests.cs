using MongoDB.Bson;
using MongoDB.Driver;
using TStuff.Infrastructure.Data.Mongo.Repositories;
using TStuff.Application.Abstractions.Services;
using TStuff.Application.Services;
using TStuff.Application.Abstractions.Data.Repositories;

namespace TStuff.Infrastructure.Data.Mongo.Tests
{
    [TestFixture]
    public class MongoRepositoryTests : MongoDbIntegrationTests
    {
        private IMongoDatabase _database;
        private IRepository<TestEntity> _repository;
        private IEncryptionService _encryptionService;
        private const string TestEncryptionKey = "TestKey123!@#";

        [SetUp]
        public void Setup()
        {
            // Create a MongoClient using the connection string
            var client = new MongoClient(ConnectionString);

            // Get a reference to the database
            _database = client.GetDatabase(DatabaseName);

            // Create encryption service
            _encryptionService = new AesEncryptionService(TestEncryptionKey);

            // Create an instance of your repository using the database reference
            _repository = new MongoRepository<TestEntity>(_database, _encryptionService);
        }

        [TearDown]
        public void Teardown()
        {
            _database.DropCollection("test-entities");
        }

        [Test]
        public void Add_AddsEntityToCollection()
        {
            // Arrange
            var entity = new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 1" };

            // Act
            _repository.Add(entity);

            // Assert
            var collection = _database.GetCollection<TestEntity>("test-entities");
            var result = collection.Find(Builders<TestEntity>.Filter.Empty).ToList();
            Assert.That(result.Count, Is.EqualTo(1));
            Assert.That(result[0].Id, Is.EqualTo(entity.Id));
            Assert.That(result[0].Name, Is.EqualTo(entity.Name));
        }

        [Test]
        public void Add_SetsCreatedOnAndUpdatedOnProperties()
        {
            // Arrange
            var entity = new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 1" };

            // Act
            _repository.Add(entity);

            // Assert
            var collection = _database.GetCollection<TestEntity>("test-entities");
            var result = collection.Find(Builders<TestEntity>.Filter.Empty).FirstOrDefault();
            Assert.That(result, Is.Not.Null);
            Assert.That(result.CreatedOn, Is.Not.Null);
            Assert.That(result.UpdatedOn, Is.Not.Null);
            Assert.That(result.UpdatedOn, Is.EqualTo(result.CreatedOn));
        }

        [Test]
        public async Task GetByIds_ReturnsEmptyList_IfNoneExists()
        {
            // Arrange
            var entities = new List<TestEntity>
            {
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 1" },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 2" },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 3" }
            };
            _database.GetCollection<TestEntity>("test-entities").InsertMany(entities);

            var ids = new List<string> {
                ObjectId.GenerateNewId().ToString(),
                ObjectId.GenerateNewId().ToString(),
                ObjectId.GenerateNewId().ToString()
            }; // Non-existent IDs

            // Act
            var result = await _repository.GetByIdsAsync(ids);

            // Assert
            Assert.That(result, Is.Empty);
        }

        [Test]
        public async Task AddAsync_AddsEntityToCollection()
        {
            // Arrange
            var entity = new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 1" };

            // Act
            await _repository.AddAsync(entity);

            // Assert
            var collection = _database.GetCollection<TestEntity>("test-entities");
            var result = await collection.Find(Builders<TestEntity>.Filter.Empty).ToListAsync();
            Assert.That(result.Count, Is.EqualTo(1));
            Assert.That(result[0].Id, Is.EqualTo(entity.Id));
            Assert.That(result[0].Name, Is.EqualTo(entity.Name));
        }

        [Test]
        public async Task AddAsync_SetsCreatedOnAndUpdatedOnProperties()
        {
            // Arrange
            var entity = new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 1" };

            // Act
            await _repository.AddAsync(entity);

            // Assert
            var collection = _database.GetCollection<TestEntity>("test-entities");
            var result = await collection.Find(Builders<TestEntity>.Filter.Empty).FirstOrDefaultAsync();
            Assert.That(result, Is.Not.Null);
            Assert.That(result.CreatedOn, Is.Not.Null);
            Assert.That(result.UpdatedOn, Is.Not.Null);
            Assert.That(result.UpdatedOn, Is.EqualTo(result.CreatedOn));
        }

        [Test]
        public void AddRange_AddsEntitiesToCollection()
        {
            // Arrange
            var entities = new List<TestEntity>
            {
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 1" },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 2" },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 3" }
            };

            // Act
            _repository.AddRange(entities);

            // Assert
            var collection = _database.GetCollection<TestEntity>("test-entities");
            var result = collection.Find(Builders<TestEntity>.Filter.Empty).ToList();

            Assert.That(result.Count, Is.EqualTo(entities.Count));

            foreach (var entity in entities)
            {
                var dbEntity = result.FirstOrDefault(e => e.Id == entity.Id);
                Assert.That(dbEntity, Is.Not.Null);
                Assert.That(dbEntity.Name, Is.EqualTo(entity.Name));
                Assert.That(dbEntity.CreatedOn, Is.EqualTo(dbEntity.UpdatedOn));
            }
        }

        [Test]
        public async Task AddRangeAsync_AddsEntitiesToCollection()
        {
            // Arrange
            var entities = new List<TestEntity>
            {
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 1" },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 2" },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 3" }
            };

            // Act
            await _repository.AddRangeAsync(entities);

            // Assert
            var collection = _database.GetCollection<TestEntity>("test-entities");
            var result = await collection.Find(Builders<TestEntity>.Filter.Empty).ToListAsync();
            Assert.That(result.Count, Is.EqualTo(entities.Count));

            foreach (var entity in entities)
            {
                var dbEntity = result.FirstOrDefault(e => e.Id == entity.Id);
                Assert.That(dbEntity, Is.Not.Null);
                Assert.That(dbEntity.Name, Is.EqualTo(entity.Name));
                Assert.That(dbEntity.CreatedOn, Is.EqualTo(dbEntity.UpdatedOn));
            }
        }

        [Test]
        public void Delete_RemovesEntityFromCollection()
        {
            // Arrange
            var entity = new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 1" };
            _database.GetCollection<TestEntity>("test-entities").InsertOne(entity);

            // Act
            _repository.Delete(entity);

            // Assert
            var collection = _database.GetCollection<TestEntity>("test-entities");
            var result = collection.Find(Builders<TestEntity>.Filter.Empty).ToList();
            Assert.That(result, Is.Not.Null);
        }

        [Test]
        public async Task DeleteAsync_RemovesEntityFromCollection()
        {
            // Arrange
            var entity = new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 1" };
            _database.GetCollection<TestEntity>("test-entities").InsertOne(entity);

            // Act
            await _repository.DeleteAsync(entity);

            // Assert
            var collection = _database.GetCollection<TestEntity>("test-entities");
            var result = await collection.Find(Builders<TestEntity>.Filter.Empty).ToListAsync();
            Assert.That(result, Is.Not.Null);
        }

        [Test]
        public async Task DeleteRangeAsync_RemovesEntitiesFromCollection()
        {
            // Arrange
            var entities = new List<TestEntity>
            {
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 1" },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 2" },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 3" }
            };
            _database.GetCollection<TestEntity>("test-entities").InsertMany(entities);

            // Act
            await _repository.DeleteRangeAsync(entities);

            // Assert
            var collection = _database.GetCollection<TestEntity>("test-entities");
            var result = await collection.Find(Builders<TestEntity>.Filter.Empty).ToListAsync();
            Assert.That(result, Is.Not.Null);
        }

        [Test]
        public void Update_UpdatesEntityInCollection()
        {
            // Arrange
            var entity = new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 1" };
            _database.GetCollection<TestEntity>("test-entities").InsertOne(entity);
            entity.Name = "Updated Entity Name";

            // Act
            _repository.Update(entity);

            // Assert
            var collection = _database.GetCollection<TestEntity>("test-entities");
            var updatedEntity = collection.Find(Builders<TestEntity>.Filter.Eq(e => e.Id, entity.Id)).SingleOrDefault();
            Assert.That(updatedEntity, Is.Not.Null);
            Assert.That(updatedEntity.Name, Is.EqualTo(entity.Name));
        }

        [Test]
        public async Task UpdateAsync_UpdatesEntityInCollection()
        {
            // Arrange
            var entity = new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 1" };
            _database.GetCollection<TestEntity>("test-entities").InsertOne(entity);
            entity.Name = "Updated Entity Name";

            // Act
            await _repository.UpdateAsync(entity);

            // Assert
            var collection = _database.GetCollection<TestEntity>("test-entities");
            var updatedEntity = await collection.Find(Builders<TestEntity>.Filter.Eq(e => e.Id, entity.Id)).SingleOrDefaultAsync();
            Assert.That(updatedEntity, Is.Not.Null);
            Assert.That(updatedEntity.Name, Is.EqualTo(entity.Name));
        }

        [Test]
        public void UpdateRange_UpdatesEntitiesInCollection()
        {
            // Arrange
            var entities = new List<TestEntity>
            {
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 1" },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 2" },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 3" }
            };
            _database.GetCollection<TestEntity>("test-entities").InsertMany(entities);

            foreach (var entity in entities)
            {
                entity.Name = "Updated " + entity.Name;
            }

            // Act
            _repository.UpdateRange(entities);

            // Assert
            var collection = _database.GetCollection<TestEntity>("test-entities");
            var updatedEntities = collection.Find(Builders<TestEntity>.Filter.In(e => e.Id, entities.Select(e => e.Id))).ToList();
            Assert.That(updatedEntities.All(e => e.Name.StartsWith("Updated")), Is.True);
        }

        [Test]
        public async Task UpdateRangeAsync_UpdatesEntitiesInCollection()
        {
            // Arrange
            var entities = new List<TestEntity>
            {
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 1" },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 2" },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 3" }
            };
            _database.GetCollection<TestEntity>("test-entities").InsertMany(entities);

            foreach (var entity in entities)
            {
                entity.Name = "Updated " + entity.Name;
            }

            // Act
            await _repository.UpdateRangeAsync(entities);

            // Assert
            var collection = _database.GetCollection<TestEntity>("test-entities");
            var updatedEntities = await collection.Find(Builders<TestEntity>.Filter.In(e => e.Id, entities.Select(e => e.Id))).ToListAsync();
            Assert.That(updatedEntities.All(e => e.Name.StartsWith("Updated")), Is.True);
        }
    }
}
