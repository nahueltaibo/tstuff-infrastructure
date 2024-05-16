using Mongo2Go;
using MongoDB.Driver;
using TStuff.Data.Mongo.Repositories;
using TStuff.Data.Repositories.Abstractions;

namespace TStuff.Data.Mongo.Tests
{
    [TestFixture]
    public class ReadOnlyMongoRepositoryTests
    {
        private MongoDbRunner _runner;
        private IMongoDatabase _database;
        private IReadOnlyRepository<TestEntity> _repository;

        [SetUp]
        public void Setup()
        {
            _runner = MongoDbRunner.Start();
            var client = new MongoClient(_runner.ConnectionString);
            _database = client.GetDatabase("testdb");
            _repository = new ReadOnlyMongoRepository<TestEntity>(_database);
        }

        [TearDown]
        public void Teardown()
        {
            _runner.Dispose();
        }

        [Test]
        public void GetAll_ReturnsAllEntities()
        {
            // Arrange
            var entities = new List<TestEntity>
            {
                new TestEntity { Id = "1", Name = "Entity 1" },
                new TestEntity { Id = "2", Name = "Entity 2" },
                new TestEntity { Id = "3", Name = "Entity 3" }
            };
            _database.GetCollection<TestEntity>("testEntities").InsertMany(entities);

            // Act
            var result = _repository.GetAll().ToList();

            // Assert
            Assert.AreEqual(entities.Count, result.Count);
            Assert.IsTrue(result.All(e => entities.Any(ee => ee.Id == e.Id && ee.Name == e.Name)));
        }

        [Test]
        public async Task GetById_ReturnsEntity_IfExists()
        {
            // Arrange
            var entity = new TestEntity { Id = "1", Name = "Entity 1" };
            _database.GetCollection<TestEntity>("testEntities").InsertOne(entity);

            // Act
            var result = await _repository.GetByIdAsync("1");

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual(entity.Id, result.Id);
            Assert.AreEqual(entity.Name, result.Name);
        }

        [Test]
        public async Task GetByIds_ReturnsEntities_IfExists()
        {
            // Arrange
            var entities = new List<TestEntity>
            {
                new TestEntity { Id = "1", Name = "Entity 1" },
                new TestEntity { Id = "2", Name = "Entity 2" },
                new TestEntity { Id = "3", Name = "Entity 3" }
            };
            _database.GetCollection<TestEntity>("testEntities").InsertMany(entities);

            var ids = new List<string> { "1", "2", "3" };

            // Act
            var result = await _repository.GetByIdsAsync(ids);

            // Assert
            Assert.AreEqual(entities.Count, result.Count());
            Assert.IsTrue(result.All(e => entities.Any(ee => ee.Id == e.Id && ee.Name == e.Name)));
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
            _database.GetCollection<TestEntity>("testEntities").InsertMany(entities);

            var ids = new List<string> { "4", "5", "6" }; // Non-existent IDs

            // Act
            var result = await _repository.GetByIdsAsync(ids);

            // Assert
            Assert.IsEmpty(result);
        }
    }
}
