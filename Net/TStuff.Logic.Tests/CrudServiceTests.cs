using Amazon.Auth.AccessControlPolicy;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;
using Moq;
using System.Linq;
using TStuff.Data.Repositories;
using TStuff.Logic.Services;

namespace TStuff.Logic.Tests
{
    public class CrudServiceTests : CrudService<TestDocument>
    {
        private static Mock<IRepository<TestDocument>> _repositoryMock = new();

        public CrudServiceTests() : base(_repositoryMock.Object)
        {
        }

        [SetUp]
        public void Setup()
        {
        }

        [Test]
        public void BuildFilter_CreatesFilterForValidProperties()
        {
            var filterString = @"
{
	""q"":""theQuery"",
	""name"":""theName""
}";

            // Build the filter from the JSON string
            var filter = this.BuildFilter(filterString);

            // Convert the FilterDefinition to a BsonDocument
            BsonDocument filterDocument = filter.Render(BsonSerializer.SerializerRegistry.GetSerializer<TestDocument>(), BsonSerializer.SerializerRegistry);

            Assert.That(filterDocument.Contains("name"));
            Assert.That(filterDocument.Values.Select(v => v.ToString()).Contains("/theName/i"));
        }

        [Test]
        public void BuildFilter_DoesNotCreatesFilterForInvalidProperties()
        {
            var filterString = @"
{
	""q"":""theQuery""
}";

            // Build the filter from the JSON string
            var filter = this.BuildFilter(filterString);

            // Convert the FilterDefinition to a BsonDocument
            BsonDocument filterDocument = filter.Render(BsonSerializer.SerializerRegistry.GetSerializer<TestDocument>(), BsonSerializer.SerializerRegistry);

            Assert.That(filterDocument.Contains("q"), Is.False);
        }
    }
}