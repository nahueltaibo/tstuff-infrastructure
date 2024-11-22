using MongoDB.Bson;
using MongoDB.Driver;
using TStuff.Data.Mongo.Repositories;
using TStuff.Data.Repositories.Abstractions;

namespace TStuff.Data.Mongo.Tests
{
    [TestFixture]
    public class MongoEntityRemoverTests : MongoDbIntegrationTests
    {
        private IMongoDatabase _database;
        private IDeleteRepository<TestEntity> _remover;
        private IMongoCollection<TestEntity> _collection;

        [SetUp]
        public void Setup()
        {
            var client = new MongoClient(ConnectionString);
            _database = client.GetDatabase(DatabaseName);
            _remover = new MongoDeleteRepository<TestEntity>(_database);
            _collection = _database.GetCollection<TestEntity>("test-entities");
        }

        [TearDown]
        public void Teardown()
        {
            _database.DropCollection("test-entities");
        }

        [Test]
        public async Task DeleteAsync_RemovesEntityFromCollection()
        {
            // Arrange
            var entity = new TestEntity 
            { 
                Id = ObjectId.GenerateNewId().ToString(),
                Name = "Test Entity"
            };
            await _collection.InsertOneAsync(entity);

            // Act
            await _remover.DeleteAsync(entity);

            // Assert
            var result = await _collection.Find(e => e.Id == entity.Id).FirstOrDefaultAsync();
            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task DeleteAsync_DoesNotThrow_WhenEntityDoesNotExist()
        {
            // Arrange
            var entity = new TestEntity 
            { 
                Id = ObjectId.GenerateNewId().ToString(),
                Name = "Non-existent Entity"
            };

            // Act & Assert
            Assert.DoesNotThrowAsync(async () => await _remover.DeleteAsync(entity));
        }

        [Test]
        public async Task DeleteRangeAsync_RemovesMultipleEntities()
        {
            // Arrange
            var entities = new[]
            {
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 1" },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 2" },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 3" }
            };
            await _collection.InsertManyAsync(entities);

            // Act
            await _remover.DeleteRangeAsync(entities);

            // Assert
            var result = await _collection.Find(Builders<TestEntity>.Filter.In(e => e.Id, entities.Select(e => e.Id)))
                .ToListAsync();
            Assert.That(result, Is.Empty);
        }

        [Test]
        public async Task DeleteRangeAsync_RemovesOnlySpecifiedEntities()
        {
            // Arrange
            var entitiesToDelete = new[]
            {
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Delete 1" },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Delete 2" }
            };
            var entitiesToKeep = new[]
            {
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Keep 1" },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Keep 2" }
            };
            
            var allEntities = entitiesToDelete.Concat(entitiesToKeep);
            await _collection.InsertManyAsync(allEntities);

            // Act
            await _remover.DeleteRangeAsync(entitiesToDelete);

            // Assert
            var remainingEntities = await _collection.Find(Builders<TestEntity>.Filter.Empty).ToListAsync();
            Assert.That(remainingEntities.Count, Is.EqualTo(entitiesToKeep.Length));
            foreach (var entity in entitiesToKeep)
            {
                var foundEntity = remainingEntities.FirstOrDefault(e => e.Id == entity.Id);
                Assert.That(foundEntity, Is.Not.Null);
                Assert.That(foundEntity.Name, Is.EqualTo(entity.Name));
            }
        }

        [Test]
        public async Task DeleteRangeAsync_HandlesEmptyCollection()
        {
            // Arrange
            var entities = Array.Empty<TestEntity>();

            // Act & Assert
            Assert.DoesNotThrowAsync(async () => await _remover.DeleteRangeAsync(entities));
        }

        [Test]
        public async Task DeleteRangeAsync_DoesNotThrow_WhenEntitiesDoNotExist()
        {
            // Arrange
            var nonExistentEntities = new[]
            {
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Non-existent 1" },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Non-existent 2" }
            };

            // Act & Assert
            Assert.DoesNotThrowAsync(async () => await _remover.DeleteRangeAsync(nonExistentEntities));
        }

        [Test]
        public async Task DeleteRangeAsync_HandlesPartiallyExistingEntities()
        {
            // Arrange
            var existingEntity = new TestEntity 
            { 
                Id = ObjectId.GenerateNewId().ToString(),
                Name = "Existing Entity" 
            };
            await _collection.InsertOneAsync(existingEntity);

            var entities = new[]
            {
                existingEntity,
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Non-existent Entity" }
            };

            // Act
            await _remover.DeleteRangeAsync(entities);

            // Assert
            var result = await _collection.Find(Builders<TestEntity>.Filter.Empty).ToListAsync();
            Assert.That(result, Is.Empty);
        }
    }
} 