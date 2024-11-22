using MongoDB.Bson;
using MongoDB.Driver;
using TStuff.Data.Mongo.Repositories;
using TStuff.Data.Repositories.Abstractions;

namespace TStuff.Data.Mongo.Tests
{
    [TestFixture]
    public class MongoEntityFinderTests : MongoDbIntegrationTests
    {
        private IMongoDatabase _database;
        private IGetRepository<TestEntity> _finder;

        [SetUp]
        public void Setup()
        {
            // Create a MongoClient using the connection string
            var client = new MongoClient(ConnectionString);

            // Get a reference to the database
            _database = client.GetDatabase(DatabaseName);

            // Create an instance of your finder using the database reference
            _finder = new MongoGetRepository<TestEntity>(_database);
        }

        [TearDown]
        public void Teardown()
        {
            _database.DropCollection("test-entities");
        }

        [Test]
        public async Task GetByIdAsync_ReturnsNull_WhenEntityDoesNotExist()
        {
            // Arrange
            var id = ObjectId.GenerateNewId().ToString();

            // Act
            var result = await _finder.GetByIdAsync(id);

            // Assert
            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task GetByIdAsync_ReturnsEntity_WhenEntityExists()
        {
            // Arrange
            var entity = new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Test Entity" };
            await _database.GetCollection<TestEntity>("test-entities").InsertOneAsync(entity);

            // Act
            var result = await _finder.GetByIdAsync(entity.Id);

            // Assert
            Assert.That(result, Is.Not.Null);
            Assert.That(result.Id, Is.EqualTo(entity.Id));
            Assert.That(result.Name, Is.EqualTo(entity.Name));
        }

        [Test]
        public async Task GetByIdsAsync_ReturnsEmptyList_WhenNoEntitiesExist()
        {
            // Arrange
            var ids = new[] 
            { 
                ObjectId.GenerateNewId().ToString(),
                ObjectId.GenerateNewId().ToString() 
            };

            // Act
            var result = await _finder.GetByIdsAsync(ids);

            // Assert
            Assert.That(result, Is.Empty);
        }

        [Test]
        public async Task GetByIdsAsync_ReturnsOnlyExistingEntities()
        {
            // Arrange
            var existingEntities = new[]
            {
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 1" },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 2" }
            };
            await _database.GetCollection<TestEntity>("test-entities").InsertManyAsync(existingEntities);

            var ids = new[]
            {
                existingEntities[0].Id,
                existingEntities[1].Id,
                ObjectId.GenerateNewId().ToString() // Non-existent ID
            };

            // Act
            var result = await _finder.GetByIdsAsync(ids);

            // Assert
            Assert.That(result.Count(), Is.EqualTo(2));
            Assert.That(result.Select(e => e.Id), Is.EquivalentTo(existingEntities.Select(e => e.Id)));
        }

        [Test]
        public async Task GetByIdsAsync_ReturnsAllEntities_WhenAllExist()
        {
            // Arrange
            var entities = new[]
            {
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 1" },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 2" },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 3" }
            };
            await _database.GetCollection<TestEntity>("test-entities").InsertManyAsync(entities);

            // Act
            var result = await _finder.GetByIdsAsync(entities.Select(e => e.Id));

            // Assert
            Assert.That(result.Count(), Is.EqualTo(entities.Length));
            foreach (var entity in entities)
            {
                var foundEntity = result.FirstOrDefault(e => e.Id == entity.Id);
                Assert.That(foundEntity, Is.Not.Null);
                Assert.That(foundEntity.Name, Is.EqualTo(entity.Name));
            }
        }
    }
} 