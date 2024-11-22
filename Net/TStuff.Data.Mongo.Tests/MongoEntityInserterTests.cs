using MongoDB.Bson;
using MongoDB.Driver;
using TStuff.Data.Mongo.Repositories;
using TStuff.Data.Repositories.Abstractions;

namespace TStuff.Data.Mongo.Tests
{
    [TestFixture]
    public class MongoEntityInserterTests : MongoDbIntegrationTests
    {
        private IMongoDatabase _database;
        private ICreateRepository<TestEntity> _inserter;

        [SetUp]
        public void Setup()
        {
            var client = new MongoClient(ConnectionString);
            _database = client.GetDatabase(DatabaseName);
            _inserter = new MongoCreateRepository<TestEntity>(_database);
        }

        [TearDown]
        public void Teardown()
        {
            _database.DropCollection("test-entities");
        }

        [Test]
        public async Task AddAsync_InsertsEntityToCollection()
        {
            // Arrange
            var entity = new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Test Entity" };

            // Act
            await _inserter.AddAsync(entity);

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
            var entity = new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Test Entity" };

            // Act
            await _inserter.AddAsync(entity);

            // Assert
            var collection = _database.GetCollection<TestEntity>("test-entities");
            var result = await collection.Find(Builders<TestEntity>.Filter.Empty).FirstOrDefaultAsync();
            Assert.That(result, Is.Not.Null);
            Assert.That(result.CreatedOn, Is.Not.Null);
            Assert.That(result.UpdatedOn, Is.Not.Null);
            Assert.That(result.UpdatedOn, Is.EqualTo(result.CreatedOn));
        }

        [Test]
        public async Task AddRangeAsync_InsertsEntitiesToCollection()
        {
            // Arrange
            var entities = new[]
            {
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 1" },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 2" },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 3" }
            };

            // Act
            await _inserter.AddRangeAsync(entities);

            // Assert
            var collection = _database.GetCollection<TestEntity>("test-entities");
            var result = await collection.Find(Builders<TestEntity>.Filter.Empty).ToListAsync();
            Assert.That(result.Count, Is.EqualTo(entities.Length));

            foreach (var entity in entities)
            {
                var insertedEntity = result.FirstOrDefault(e => e.Id == entity.Id);
                Assert.That(insertedEntity, Is.Not.Null);
                Assert.That(insertedEntity.Name, Is.EqualTo(entity.Name));
            }
        }

        [Test]
        public async Task AddRangeAsync_SetsCreatedOnAndUpdatedOnPropertiesForAllEntities()
        {
            // Arrange
            var entities = new[]
            {
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 1" },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 2" },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 3" }
            };

            // Act
            await _inserter.AddRangeAsync(entities);

            // Assert
            var collection = _database.GetCollection<TestEntity>("test-entities");
            var result = await collection.Find(Builders<TestEntity>.Filter.Empty).ToListAsync();
            
            Assert.That(result.Count, Is.EqualTo(entities.Length));
            
            var firstEntityTimestamp = result[0].CreatedOn;
            Assert.That(firstEntityTimestamp, Is.Not.Null);

            foreach (var entity in result)
            {
                Assert.That(entity.CreatedOn, Is.EqualTo(firstEntityTimestamp), "All entities should have the same timestamp");
                Assert.That(entity.UpdatedOn, Is.EqualTo(entity.CreatedOn), "UpdatedOn should equal CreatedOn for new entities");
            }
        }

        [Test]
        public async Task AddRangeAsync_HandlesEmptyCollection()
        {
            // Arrange
            var entities = Array.Empty<TestEntity>();

            // Act
            await _inserter.AddRangeAsync(entities);

            // Assert
            var collection = _database.GetCollection<TestEntity>("test-entities");
            var result = await collection.Find(Builders<TestEntity>.Filter.Empty).ToListAsync();
            Assert.That(result, Is.Empty);
        }

        [Test]
        public async Task AddAsync_PreservesAllEntityProperties()
        {
            // Arrange
            var entity = new TestEntity 
            { 
                Id = ObjectId.GenerateNewId().ToString(),
                Name = "Test Entity",
            };

            // Act
            await _inserter.AddAsync(entity);

            // Assert
            var collection = _database.GetCollection<TestEntity>("test-entities");
            var result = await collection.Find(e => e.Id == entity.Id).FirstOrDefaultAsync();
            
            Assert.That(result, Is.Not.Null);
            Assert.That(result.Name, Is.EqualTo(entity.Name));
        }
    }
} 