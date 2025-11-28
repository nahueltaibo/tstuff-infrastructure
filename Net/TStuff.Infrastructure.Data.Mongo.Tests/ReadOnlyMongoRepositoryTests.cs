using MongoDB.Bson;
using MongoDB.Driver;
using TStuff.Infrastructure.Data.Mongo.Repositories;
using TStuff.Application.Abstractions.Services;
using TStuff.Application.Services;
using TStuff.Application.Abstractions.Data.Repositories;

namespace TStuff.Infrastructure.Data.Mongo.Tests
{
    [TestFixture]
    public class ReadOnlyMongoRepositoryTests : MongoDbIntegrationTests
    {
        private IMongoDatabase _database;
        private IReadOnlyRepository<TestEntity> _repository;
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
            _repository = new ReadOnlyMongoRepository<TestEntity>(_database, _encryptionService);
        }

        [TearDown]
        public void Teardown()
        {
            // Remove all entries from the collection
            var collection = _database.GetCollection<TestEntity>("test-entities");
            collection.DeleteMany(Builders<TestEntity>.Filter.Empty);
        }

        [Test]
        public void GetAll_ReturnsAllEntities()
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
            var result = _repository.GetAll().ToList();

            // Assert
            Assert.That(result.Count, Is.EqualTo(entities.Count));
            Assert.That(result.All(e => entities.Any(ee => ee.Id == e.Id && ee.Name == e.Name)), Is.True);
        }

        [Test]
        public async Task GetById_ReturnsEntity_IfExists()
        {
            // Arrange
            var entity = new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 1" };
            _database.GetCollection<TestEntity>("test-entities").InsertOne(entity);

            // Act
            var result = await _repository.GetByIdAsync(entity.Id);

            // Assert
            Assert.That(result, Is.Not.Null);
            Assert.That(result.Id, Is.EqualTo(entity.Id));
            Assert.That(result.Name, Is.EqualTo(entity.Name));
        }

        [Test]
        public async Task GetByIds_ReturnsEntities_IfExists()
        {
            // Arrange
            var entities = new List<TestEntity>
            {
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 1" },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 2" },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 3" }
            };
            _database.GetCollection<TestEntity>("test-entities").InsertMany(entities);

            var ids = new List<string> { entities[0].Id, entities[1].Id, entities[2].Id };

            // Act
            var result = await _repository.GetByIdsAsync(ids);

            // Assert
            Assert.That(result.Count(), Is.EqualTo(entities.Count));
            Assert.That(result.All(e => entities.Any(ee => ee.Id == e.Id && ee.Name == e.Name)), Is.True);
        }
    }
}
