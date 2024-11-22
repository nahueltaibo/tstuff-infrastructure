using MongoDB.Bson;
using MongoDB.Driver;
using TStuff.Data.Mongo.Repositories;
using TStuff.Data.Repositories.Abstractions;

namespace TStuff.Data.Mongo.Tests
{
    [TestFixture]
    public class MongoEntityQueryTests : MongoDbIntegrationTests
    {
        private IMongoDatabase _database;
        private IQueryRepository<TestEntity> _query;
        private IMongoCollection<TestEntity> _collection;

        [SetUp]
        public void Setup()
        {
            var client = new MongoClient(ConnectionString);
            _database = client.GetDatabase(DatabaseName);
            _query = new MongoQueryRepository<TestEntity>(_database);
            _collection = _database.GetCollection<TestEntity>("test-entities");
        }

        [TearDown]
        public void Teardown()
        {
            _database.DropCollection("test-entities");
        }

        [Test]
        public void GetAll_ReturnsEmptyQueryable_WhenCollectionIsEmpty()
        {
            // Act
            var result = _query.GetAll();

            // Assert
            Assert.That(result, Is.Not.Null);
            Assert.That(result.Count(), Is.EqualTo(0));
        }

        [Test]
        public async Task GetAll_ReturnsAllEntities()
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
            var result = _query.GetAll();

            // Assert
            Assert.That(result.Count(), Is.EqualTo(entities.Length));
            foreach (var entity in entities)
            {
                var foundEntity = result.FirstOrDefault(e => e.Id == entity.Id);
                Assert.That(foundEntity, Is.Not.Null);
                Assert.That(foundEntity.Name, Is.EqualTo(entity.Name));
            }
        }

        [Test]
        public async Task GetAll_SupportsLinqOperations()
        {
            // Arrange
            var entities = new[]
            {
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Alpha" },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Beta" },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Gamma" }
            };
            await _collection.InsertManyAsync(entities);

            // Act
            var result = _query.GetAll()
                .Where(e => e.Name.StartsWith("B"))
                .OrderBy(e => e.Name);

            // Assert
            Assert.That(result.Count(), Is.EqualTo(1));
            Assert.That(result.First().Name, Is.EqualTo("Beta"));
        }

        [Test]
        public async Task GetAll_SupportsProjection()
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
            var result = _query.GetAll()
                .Select(e => new { e.Id, e.Name })
                .ToList();

            // Assert
            Assert.That(result.Count, Is.EqualTo(entities.Length));
            foreach (var entity in entities)
            {
                var projection = result.FirstOrDefault(e => e.Id == entity.Id);
                Assert.That(projection, Is.Not.Null);
                Assert.That(projection.Name, Is.EqualTo(entity.Name));
            }
        }

        [Test]
        public async Task GetAll_SupportsSkipAndTake()
        {
            // Arrange
            var entities = new[]
            {
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 1" },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 2" },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 3" },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 4" },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 5" }
            };
            await _collection.InsertManyAsync(entities);

            // Act
            var result = _query.GetAll()
                .OrderBy(e => e.Name)
                .Skip(2)
                .Take(2)
                .ToList();

            // Assert
            Assert.That(result.Count, Is.EqualTo(2));
            Assert.That(result[0].Name, Is.EqualTo("Entity 3"));
            Assert.That(result[1].Name, Is.EqualTo("Entity 4"));
        }
    }
} 