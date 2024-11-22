using MongoDB.Bson;
using MongoDB.Driver;
using TStuff.Data.Mongo.Repositories;
using TStuff.Data.Repositories.Abstractions;
using TStuff.Model.Exceptions;

namespace TStuff.Data.Mongo.Tests
{
    [TestFixture]
    public class MongoEntityModifierTests : MongoDbIntegrationTests
    {
        private IMongoDatabase _database;
        private IUpdateRepository<TestEntity> _modifier;
        private IMongoCollection<TestEntity> _collection;
        private static readonly TimeSpan AllowedTimeDifference = TimeSpan.FromMilliseconds(1);

        [SetUp]
        public void Setup()
        {
            var client = new MongoClient(ConnectionString);
            _database = client.GetDatabase(DatabaseName);
            _modifier = new MongoUpdateRepository<TestEntity>(_database);
            _collection = _database.GetCollection<TestEntity>("test-entities");
        }

        [TearDown]
        public void Teardown()
        {
            _database.DropCollection("test-entities");
        }

        private static void AssertDateTimesAreEqual(DateTime expected, DateTime actual)
        {
            var difference = (expected - actual).Duration();
            Assert.That(difference, Is.LessThanOrEqualTo(AllowedTimeDifference), 
                $"DateTime difference ({difference.TotalMilliseconds}ms) exceeds allowed difference ({AllowedTimeDifference.TotalMilliseconds}ms)");
        }

        [Test]
        public async Task UpdateAsync_UpdatesEntityInCollection()
        {
            // Arrange
            var initialTime = DateTime.UtcNow.AddHours(-1);
            var entity = new TestEntity 
            { 
                Id = ObjectId.GenerateNewId().ToString(), 
                Name = "Original Name",
                CreatedOn = initialTime,
                UpdatedOn = initialTime
            };
            await _collection.InsertOneAsync(entity);

            entity.Name = "Updated Name";

            // Act
            await _modifier.UpdateAsync(entity);

            // Assert
            var result = await _collection.Find(e => e.Id == entity.Id).FirstOrDefaultAsync();
            Assert.That(result, Is.Not.Null);
            Assert.That(result.Name, Is.EqualTo("Updated Name"));
            Assert.That(result.UpdatedOn, Is.GreaterThan(initialTime));
            AssertDateTimesAreEqual(initialTime, result.CreatedOn.Value);
        }

        [Test]
        public async Task UpdateAsync_PreservesOtherProperties()
        {
            // Arrange
            var initialTime = DateTime.UtcNow.AddHours(-1);
            var entity = new TestEntity 
            { 
                Id = ObjectId.GenerateNewId().ToString(),
                Name = "Original Name",
                CreatedOn = initialTime,
                UpdatedOn = initialTime
            };
            await _collection.InsertOneAsync(entity);

            entity.Name = "Updated Name";

            // Act
            await _modifier.UpdateAsync(entity);

            // Assert
            var result = await _collection.Find(e => e.Id == entity.Id).FirstOrDefaultAsync();
            Assert.That(result, Is.Not.Null);
            AssertDateTimesAreEqual(initialTime, result.CreatedOn.Value);
            Assert.That(result.UpdatedOn, Is.GreaterThan(initialTime));
        }

        [Test]
        public async Task UpdateRangeAsync_UpdatesMultipleEntities()
        {
            // Arrange
            var initialTime = DateTime.UtcNow.AddHours(-1);
            var entities = new[]
            {
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 1", CreatedOn = initialTime, UpdatedOn = initialTime },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 2", CreatedOn = initialTime, UpdatedOn = initialTime },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 3", CreatedOn = initialTime, UpdatedOn = initialTime }
            };
            await _collection.InsertManyAsync(entities);

            foreach (var entity in entities)
            {
                entity.Name = "Updated " + entity.Name;
            }

            // Act
            await _modifier.UpdateRangeAsync(entities);

            // Assert
            var result = await _collection.Find(Builders<TestEntity>.Filter.Empty).ToListAsync();
            Assert.That(result.Count, Is.EqualTo(entities.Length));
            
            foreach (var entity in entities)
            {
                var updatedEntity = result.FirstOrDefault(e => e.Id == entity.Id);
                Assert.That(updatedEntity, Is.Not.Null);
                Assert.That(updatedEntity.Name, Is.EqualTo(entity.Name));
                Assert.That(updatedEntity.UpdatedOn, Is.GreaterThan(initialTime));
                AssertDateTimesAreEqual(initialTime, updatedEntity.CreatedOn.Value);
            }
        }

        [Test]
        public async Task UpdateRangeAsync_SetsUpdatedOnToSameTimeForAllEntities()
        {
            // Arrange
            var initialTime = DateTime.UtcNow.AddHours(-1);
            var entities = new[]
            {
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 1", CreatedOn = initialTime, UpdatedOn = initialTime },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 2", CreatedOn = initialTime, UpdatedOn = initialTime },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Entity 3", CreatedOn = initialTime, UpdatedOn = initialTime }
            };
            await _collection.InsertManyAsync(entities);

            foreach (var entity in entities)
            {
                entity.Name = "Updated " + entity.Name;
            }

            // Act
            await _modifier.UpdateRangeAsync(entities);

            // Assert
            var result = await _collection.Find(Builders<TestEntity>.Filter.Empty).ToListAsync();
            var firstEntityUpdateTime = result[0].UpdatedOn;
            
            foreach (var entity in result)
            {
                AssertDateTimesAreEqual(firstEntityUpdateTime.Value, entity.UpdatedOn.Value);
                AssertDateTimesAreEqual(initialTime, entity.CreatedOn.Value);
            }
        }

        [Test]
        public async Task UpdateRangeAsync_HandlesEmptyCollection()
        {
            // Arrange
            var entities = Array.Empty<TestEntity>();

            // Act
            await _modifier.UpdateRangeAsync(entities);

            // Assert
            var result = await _collection.Find(Builders<TestEntity>.Filter.Empty).ToListAsync();
            Assert.That(result, Is.Empty);
        }

        [Test]
        public async Task UpdateAsync_ThrowsNotFoundException_WhenEntityDoesNotExist()
        {
            // Arrange
            var entity = new TestEntity 
            { 
                Id = ObjectId.GenerateNewId().ToString(),
                Name = "Non-existent Entity"
            };

            // Act & Assert
            var exception = Assert.ThrowsAsync<NotFoundException>(async () => 
                await _modifier.UpdateAsync(entity));
            Assert.That(exception.Message, Does.Contain(entity.Id));
            Assert.That(exception.Message, Does.Contain(nameof(TestEntity)));
        }
    }
} 