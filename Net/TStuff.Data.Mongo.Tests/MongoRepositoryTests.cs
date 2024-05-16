using MongoDB.Driver;
using TStuff.Data.Mongo.Repositories;
using TStuff.Data.Repositories.Abstractions;

namespace TStuff.Data.Mongo.Tests
{
    [TestFixture]
    public class MongoRepositoryTests : MongoDbIntegrationTests
    {
        private IMongoDatabase _database;
        private IRepository<TestEntity> _repository;

        [SetUp]
        public void Setup()
        {
            // Create a MongoClient using the connection string
            var client = new MongoClient(ConnectionString);

            // Get a reference to the database
            _database = client.GetDatabase(DatabaseName);

            // Create an instance of your repository using the database reference
            _repository = new MongoRepository<TestEntity>(_database);
        }

        [TearDown]
        public void Teardown()
        {
            // Remove all entries from the collection
            var collection = _database.GetCollection<TestEntity>("test-entities");
            collection.DeleteMany(Builders<TestEntity>.Filter.Empty);
        }

        [Test]
        public void Add_AddsEntityToCollection()
        {
            // Arrange
            var entity = new TestEntity { Id = "1", Name = "Entity 1" };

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
            var entity = new TestEntity { Id = "1", Name = "Entity 1" };

            // Act
            _repository.Add(entity);

            // Assert
            var collection = _database.GetCollection<TestEntity>("test-entities");
            var result = collection.Find(Builders<TestEntity>.Filter.Empty).FirstOrDefault();
            Assert.IsNotNull(result);
            Assert.IsNotNull(result.CreatedOn);
            Assert.IsNotNull(result.UpdatedOn);
            Assert.That(result.UpdatedOn, Is.EqualTo(result.CreatedOn));
        }

        [Test]
        public async Task GetByIds_ReturnsEmptyList_IfNoneExists()
        {
            // Arrange
            var entities = new List<TestEntity>
            {
                new TestEntity { Id = "1", Name = "Entity 1" },
                new TestEntity { Id = "2", Name = "Entity 2" },
                new TestEntity { Id = "3", Name = "Entity 3" }
            };
            _database.GetCollection<TestEntity>("test-entities").InsertMany(entities);

            var ids = new List<string> { "4", "5", "6" }; // Non-existent IDs

            // Act
            var result = await _repository.GetByIdsAsync(ids);

            // Assert
            Assert.IsEmpty(result);
        }

        [Test]
        public async Task AddAsync_AddsEntityToCollection()
        {
            // Arrange
            var entity = new TestEntity { Id = "1", Name = "Entity 1" };

            // Act
            await _repository.AddAsync(entity);

            // Assert
            var collection = _database.GetCollection<TestEntity>("test-entities");
            var result = await collection.Find(Builders<TestEntity>.Filter.Empty).ToListAsync();
            Assert.AreEqual(1, result.Count);
            Assert.AreEqual(entity.Id, result[0].Id);
            Assert.AreEqual(entity.Name, result[0].Name);
        }

        [Test]
        public async Task AddAsync_SetsCreatedOnAndUpdatedOnProperties()
        {
            // Arrange
            var entity = new TestEntity { Id = "1", Name = "Entity 1" };

            // Act
            await _repository.AddAsync(entity);

            // Assert
            var collection = _database.GetCollection<TestEntity>("test-entities");
            var result = await collection.Find(Builders<TestEntity>.Filter.Empty).FirstOrDefaultAsync();
            Assert.IsNotNull(result);
            Assert.IsNotNull(result.CreatedOn);
            Assert.IsNotNull(result.UpdatedOn);
            Assert.AreEqual(result.CreatedOn, result.UpdatedOn);
        }
    }
}
