using MongoDB.Bson;
using MongoDB.Driver;
using TStuff.Data.Mongo.Repositories;
using TStuff.Data.Mongo.Tests;
using TStuff.Logic.Services;
using TStuff.Logic.Tests.Model;
using TStuff.Model.Queries;

namespace TStuff.Logic.Tests
{
    [TestFixture]
    public class ReadonlyServiceTests : MongoDbIntegrationTests
    {
        private IMongoDatabase _database;

        [SetUp]
        public void Setup()
        {
            // Create a MongoClient using the connection string
            var client = new MongoClient(ConnectionString);

            // Get a reference to the database
            _database = client.GetDatabase(DatabaseName);
        }

        [TearDown]
        public void Teardown()
        {
            _database.DropCollection("test-entities");
        }

        [Test]
        public async Task GetAll_With_No_SearchTerm_Nor_Filter_Returns_Everything()
        {
            // Arrange
            var collection = _database.GetCollection<TestEntity>("test-entities");
            collection.InsertMany([
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Test Entity 1", Description = "Description 1" },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 2", Description = "Test Description" },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Another Entity", Description = "Another Description" }]);

            var repository = new ReadOnlyMongoRepository<TestEntity>(_database);
            var service = new ReadOnlyService<TestEntity>(repository);

            // Act
            var filteredEntities = await service.GetAllAsync();

            // Assert
            Assert.That(filteredEntities.Data.Count, Is.EqualTo(3));
        }

        [Test]
        public async Task GetAll_With_SearchTerm_FiltersByQuickSearchableProperties()
        {
            // Arrange
            var collection = _database.GetCollection<TestEntity>("test-entities");
            var entities = new List<TestEntity>([
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Test Entity 1", Description = "Description 1" },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 2", Description = "Test Description" },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Another Entity", Description = "Another Description" }]);

            collection.InsertMany(entities);

            var repository = new ReadOnlyMongoRepository<TestEntity>(_database);
            var service = new ReadOnlyService<TestEntity>(repository);

            var requestParameters = new RequestParameters
            {
                SearchTerm = "Test"
            };

            // Act
            var filteredEntities = await service.GetAllAsync(requestParameters);

            // Assert
            Assert.That(filteredEntities.Data.Count, Is.EqualTo(2));
            Assert.That(filteredEntities.Data.Any(e => e.Id == entities[0].Id));
            Assert.That(filteredEntities.Data.Any(e => e.Id == entities[1].Id));
        }

        [Test]
        public async Task SearchByQuickFilter_IgnoresNonQuickSearchableProperties()
        {
            // Arrange
            var collection = _database.GetCollection<TestEntity>("test-entities");
            collection.InsertMany([
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Test Entity 1", Description = "Description 1" },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 2", Description = "Test Description", NotQuickSearchable = "Test NotQuickSearchable" },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Another Entity", Description = "Another Description" }]);

            var repository = new ReadOnlyMongoRepository<TestEntity>(_database);
            var service = new ReadOnlyService<TestEntity>(repository);

            // Act
            var requestParameters = new RequestParameters
            {
                SearchTerm = "NotQuickSearchable"
            };
            var filteredEntities = await service.GetAllAsync(requestParameters);

            // Assert
            Assert.That(filteredEntities.Data.Count, Is.EqualTo(0));
        }
    }
}
