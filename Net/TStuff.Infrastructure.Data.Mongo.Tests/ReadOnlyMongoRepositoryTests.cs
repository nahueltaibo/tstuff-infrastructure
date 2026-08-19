using MongoDB.Bson;
using MongoDB.Driver;
using TStuff.Infrastructure.Data.Mongo.Repositories;
using TStuff.Application.Abstractions.Services;
using TStuff.Application.Extensions;
using TStuff.Application.Services;
using TStuff.Application.Abstractions.Data.Repositories;
using TStuff.Domain.Queries;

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

        // ---------- async materialization contract ----------

        private void SeedForQueryPipeline()
        {
            _database.GetCollection<TestEntity>("test-entities").InsertMany(new List<TestEntity>
            {
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Alpha widget", Description = "first", SensitiveData = "s1" },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Beta gadget", Description = "second", SensitiveData = "s2" },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Gamma widget", Description = "third", SensitiveData = "s3" },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Delta gizmo", Description = "fourth", SensitiveData = "s4" },
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "Epsilon widget", Description = "fifth", SensitiveData = "s5" }
            });
        }

        /// <summary>
        /// Composes exactly what the service layer composes. The driver only guarantees the async LINQ
        /// surface for a queryable that is still driver-backed, and it is this composed shape — not a
        /// bare <c>AsQueryable()</c> — that the paged read hands to the repository.
        /// </summary>
        private IQueryable<TestEntity> ComposedPipeline() => _repository
            .GetAll()
            .ApplySearchTerm("widget")
            .ApplyFiltering(new List<Filter>())
            .ApplySorting(new List<Sort> { new Sort { Property = "Name", Order = "asc" } });

        [Test]
        public void ComposedPipeline_StaysBackedByTheDriverAsyncInfrastructure()
        {
            var query = ComposedPipeline().ApplyPaging(1, 2);

            Assert.That(query, Is.InstanceOf<IAsyncCursorSource<TestEntity>>(),
                "the driver async extensions require an IAsyncCursorSource, which is the repository guard");
        }

        [Test]
        public async Task TryCountAsync_OverProviderPipeline_MatchesTheSynchronousCount()
        {
            SeedForQueryPipeline();
            var query = ComposedPipeline();

            var expected = query.Count();
            var actual = await _repository.TryCountAsync(query);

            Assert.Multiple(() =>
            {
                Assert.That(actual, Is.Not.Null, "a provider-backed pipeline must not degrade to the null sentinel; this does not by itself prove the override ran, which the degradation tests pin");
                Assert.That(actual, Is.EqualTo(expected));
                Assert.That(expected, Is.EqualTo(3));
            });
        }

        [Test]
        public async Task TryMaterializeAsync_OverProviderPipeline_MatchesTheSynchronousResult()
        {
            SeedForQueryPipeline();
            var query = ComposedPipeline().ApplyPaging(2, 2);

            var expected = query.ToList();
            var actual = await _repository.TryMaterializeAsync(query);

            Assert.Multiple(() =>
            {
                Assert.That(actual, Is.Not.Null, "a provider-backed pipeline must not degrade to the null sentinel; this does not by itself prove the override ran, which the degradation tests pin");
                Assert.That(actual!.Select(e => e.Id), Is.EqualTo(expected.Select(e => e.Id)));
                Assert.That(actual!.Select(e => e.Name), Is.EqualTo(new[] { "Gamma widget" }));
            });
        }

        // The driver throws ArgumentException on a foreign queryable, so degradation must be detected by
        // a type test before the call. A null here also proves the repository overrides the default
        // interface implementation rather than inheriting it.
        [Test]
        public async Task TryCountAsync_OverNonProviderBackedQueryable_ReturnsTheNullSentinel()
        {
            var foreign = new List<TestEntity>
            {
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "in memory" }
            }.AsQueryable();

            Assert.That(await _repository.TryCountAsync(foreign), Is.Null);
        }

        [Test]
        public async Task TryMaterializeAsync_OverNonProviderBackedQueryable_ReturnsTheNullSentinel()
        {
            var foreign = new List<TestEntity>
            {
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "in memory" }
            }.AsQueryable();

            Assert.That(await _repository.TryMaterializeAsync(foreign), Is.Null);
        }

        // Most consumers inject IRepository<E>, and MongoRepository re-declares that interface. Re-declaring
        // an interface re-maps its members, so this pins that the mapping still lands on the inherited
        // override rather than reverting to the synchronous default interface implementation.
        [Test]
        public async Task WriteRepository_InheritsTheAsyncOverrides()
        {
            IReadOnlyRepository<TestEntity> writeRepository =
                new MongoRepository<TestEntity>(_database, _encryptionService);
            var foreign = new List<TestEntity>
            {
                new TestEntity { Id = ObjectId.GenerateNewId().ToString(), Name = "in memory" }
            }.AsQueryable();

            var count = await writeRepository.TryCountAsync(foreign);
            var materialized = await writeRepository.TryMaterializeAsync(foreign);

            Assert.Multiple(() =>
            {
                Assert.That(count, Is.Null);
                Assert.That(materialized, Is.Null);
            });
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
