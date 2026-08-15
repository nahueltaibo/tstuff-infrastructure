using MongoDB.Bson;
using MongoDB.Driver;
using TStuff.Application.Abstractions.Data.Repositories;
using TStuff.Application.Abstractions.Services;
using TStuff.Application.Services;
using TStuff.Infrastructure.Data.Mongo.Repositories;

namespace TStuff.Infrastructure.Data.Mongo.Tests
{
    /// <summary>
    /// Covers the contract around <see cref="TStuff.Domain.Attributes.EncryptedAttribute"/>: values are stored
    /// encrypted, they round-trip unchanged, and writing never leaves ciphertext on the caller's instance.
    /// The last point is what makes repeated saves of the same instance safe.
    /// </summary>
    [TestFixture]
    public class EncryptionRoundTripTests : MongoDbIntegrationTests
    {
        private const string TestEncryptionKey = "TestKey123!@#";
        private const string CollectionName = "test-entities";
        private const string Plaintext = "top secret";

        private IMongoDatabase _database = null!;
        private IRepository<TestEntity> _repository = null!;
        private IEncryptionService _encryptionService = null!;

        [SetUp]
        public void Setup()
        {
            _database = new MongoClient(ConnectionString).GetDatabase(DatabaseName);
            _encryptionService = new AesEncryptionService(TestEncryptionKey);
            _repository = new MongoRepository<TestEntity>(_database, _encryptionService);
        }

        [TearDown]
        public void Teardown()
        {
            _database.DropCollection(CollectionName);
        }

        [Test]
        public async Task AddAsync_StoresTheValueEncrypted()
        {
            var entity = new TestEntity { Name = "Entity 1", SensitiveData = Plaintext };

            await _repository.AddAsync(entity);

            Assert.That(ReadRawSensitiveData(entity.Id!), Is.Not.EqualTo(Plaintext));
        }

        [Test]
        public async Task AddAsync_LeavesPlaintextOnTheCallersEntity()
        {
            var entity = new TestEntity { Name = "Entity 1", SensitiveData = Plaintext };

            await _repository.AddAsync(entity);

            Assert.That(entity.SensitiveData, Is.EqualTo(Plaintext));
        }

        [Test]
        public void Add_LeavesPlaintextOnTheCallersEntity()
        {
            var entity = new TestEntity { Name = "Entity 1", SensitiveData = Plaintext };

            _repository.Add(entity);

            Assert.That(entity.SensitiveData, Is.EqualTo(Plaintext));
        }

        [Test]
        public async Task UpdateAsync_LeavesPlaintextOnTheCallersEntity()
        {
            var entity = new TestEntity { Name = "Entity 1", SensitiveData = Plaintext };
            await _repository.AddAsync(entity);

            await _repository.UpdateAsync(entity);

            Assert.That(entity.SensitiveData, Is.EqualTo(Plaintext));
        }

        [Test]
        public async Task AddRangeAsync_LeavesPlaintextOnTheCallersEntities()
        {
            var entities = new List<TestEntity>
            {
                new() { Name = "Entity 1", SensitiveData = "secret one" },
                new() { Name = "Entity 2", SensitiveData = "secret two" }
            };

            await _repository.AddRangeAsync(entities);

            Assert.Multiple(() =>
            {
                Assert.That(entities[0].SensitiveData, Is.EqualTo("secret one"));
                Assert.That(entities[1].SensitiveData, Is.EqualTo("secret two"));
            });
        }

        [Test]
        public async Task AddThenRead_RoundTripsTheValue()
        {
            var entity = new TestEntity { Name = "Entity 1", SensitiveData = Plaintext };
            await _repository.AddAsync(entity);

            var reloaded = await _repository.GetByIdAsync(entity.Id!);

            Assert.That(reloaded!.SensitiveData, Is.EqualTo(Plaintext));
        }

        /// <summary>
        /// Regression: saving the same instance twice used to encrypt the already-encrypted value,
        /// leaving the stored data unrecoverable through the normal single-decrypt read path.
        /// </summary>
        [Test]
        public async Task SavingTheSameInstanceTwice_DoesNotCorruptTheValue()
        {
            var entity = new TestEntity { Name = "Entity 1", SensitiveData = Plaintext };
            await _repository.AddAsync(entity);

            entity.Name = "renamed";
            await _repository.UpdateAsync(entity);

            var reloaded = await _repository.GetByIdAsync(entity.Id!);
            Assert.Multiple(() =>
            {
                Assert.That(reloaded!.SensitiveData, Is.EqualTo(Plaintext));
                Assert.That(reloaded.Name, Is.EqualTo("renamed"));
            });
        }

        [Test]
        public async Task SavingTheSameInstanceRepeatedly_DoesNotCorruptTheValue()
        {
            var entity = new TestEntity { Name = "Entity 1", SensitiveData = Plaintext };
            await _repository.AddAsync(entity);

            for (var i = 0; i < 3; i++)
            {
                entity.Name = $"rename {i}";
                await _repository.UpdateAsync(entity);
            }

            var reloaded = await _repository.GetByIdAsync(entity.Id!);
            Assert.That(reloaded!.SensitiveData, Is.EqualTo(Plaintext));
        }

        [Test]
        public async Task UpdateRangeAsync_DoesNotCorruptRepeatedlySavedValues()
        {
            var entities = new List<TestEntity>
            {
                new() { Name = "Entity 1", SensitiveData = "secret one" },
                new() { Name = "Entity 2", SensitiveData = "secret two" }
            };
            await _repository.AddRangeAsync(entities);

            entities[0].Name = "renamed 1";
            entities[1].Name = "renamed 2";
            await _repository.UpdateRangeAsync(entities);

            var reloaded = (await _repository.GetByIdsAsync(entities.Select(e => e.Id!)))
                .OrderBy(e => e.Name)
                .ToList();

            Assert.Multiple(() =>
            {
                Assert.That(reloaded[0].SensitiveData, Is.EqualTo("secret one"));
                Assert.That(reloaded[1].SensitiveData, Is.EqualTo("secret two"));
            });
        }

        [Test]
        public async Task UpsertAsync_DoesNotCorruptTheValueOnTheSecondSave()
        {
            var entity = new TestEntity { Name = "Entity 1", SensitiveData = Plaintext };
            await _repository.UpsertAsync(entity);

            entity.Name = "renamed";
            await _repository.UpsertAsync(entity);

            var reloaded = await _repository.GetByIdAsync(entity.Id!);
            Assert.That(reloaded!.SensitiveData, Is.EqualTo(Plaintext));
        }

        private string ReadRawSensitiveData(string id)
        {
            var raw = _database.GetCollection<BsonDocument>(CollectionName)
                .Find(Builders<BsonDocument>.Filter.Eq("_id", new ObjectId(id)))
                .FirstOrDefault();

            return raw["SensitiveData"].AsString;
        }
    }
}
