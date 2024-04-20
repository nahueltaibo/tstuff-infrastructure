using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;
using Moq;
using NUnit.Framework.Internal;
using System.Linq.Expressions;
using System.Xml.Linq;
using TStuff.Data.Repositories;
using TStuff.Logic.Services;
using TStuff.Model.Queries;

namespace TStuff.Logic.Tests
{
    public class CrudServiceTests
    {
        private static Mock<IRepository<TestDocument>> repositoryMock = new();
        private CrudService<TestDocument> service;

        [SetUp]
        public void Setup()
        {
            repositoryMock = new Mock<IRepository<TestDocument>>();
            service = new CrudService<TestDocument>(repositoryMock.Object);
        }

        //        [Test]
        //        public void BuildFilter_CreatesFilterForValidProperties()
        //        {
        //            var filterString = @"
        //{
        //	""q"":""theQuery"",
        //	""name"":""theName""
        //}";

        //            // Build the filter from the JSON string
        //            var filter = this.BuildFilter(filterString);

        //            // Convert the FilterDefinition to a BsonDocument
        //            BsonDocument filterDocument = filter.Render(BsonSerializer.SerializerRegistry.GetSerializer<TestDocument>(), BsonSerializer.SerializerRegistry);

        //            Assert.That(filterDocument.Contains("name"));
        //            Assert.That(filterDocument.Values.Select(v => v.ToString()).Contains("/theName/i"));
        //        }

        //        [Test]
        //        public void BuildFilter_DoesNotCreatesFilterForInvalidProperties()
        //        {
        //            var filterString = @"
        //{
        //	""q"":""theQuery""
        //}";

        //            // Build the filter from the JSON string
        //            var filter = this.BuildFilter(filterString);

        //            // Convert the FilterDefinition to a BsonDocument
        //            BsonDocument filterDocument = filter.Render(BsonSerializer.SerializerRegistry.GetSerializer<TestDocument>(), BsonSerializer.SerializerRegistry);

        //            Assert.That(filterDocument.Contains("q"), Is.False);
        //        }

        [Test]
        public async Task CreateAsync_ReturnsDocument()
        {
            // Arrange
            var document = new TestDocument();
            repositoryMock.Setup(r => r.InsertOneAsync(document)).ReturnsAsync(document);

            // Act
            var result = await service.CreateAsync(document);

            // Assert
            Assert.That(document == result);
        }

        [Test]
        public async Task GetAllAsync_ReturnsQueryResponse()
        {
            // Arrange
            var queryParameters = new RequestParams();
            var documents = new QueryResponse<TestDocument>();
            repositoryMock.Setup(r => r.FindAsync(
                It.IsAny<FilterDefinition<TestDocument>>(),
                It.IsAny<SortDefinition<TestDocument>>(),
                It.IsAny<int>(),
                It.IsAny<int>()))
            .ReturnsAsync(documents);

            // Act
            var result = await service.GetAllAsync(queryParameters);

            // Assert
            Assert.That(documents == result);
        }

        [Test]
        public async Task GetAllByIdAsync_ReturnsDocuments()
        {
            // Arrange
            var ids = new List<string> { "id1", "id2", "id3" };
            var documents = new List<TestDocument>
            {
                new TestDocument { Id = "id1" },
                new TestDocument { Id = "id2" },
                new TestDocument { Id = "id3" }
            };

            repositoryMock.Setup(r => r.FindAsync(
                It.IsAny<FilterDefinition<TestDocument>>(),
                null,
                1,
                ids.Count()))
            .ReturnsAsync(new QueryResponse<TestDocument> { Data = documents });

            // Act
            var result = await service.GetAllByIdAsync(ids);

            // Assert
            Assert.That(documents.Count() == result.Count());
            Assert.That(documents.All(d => result.Contains(d)));
        }

        [Test]
        public async Task GetAllAsync_CallsRepositoryWithExistingPropertyFFilter()
        {
            // Arrange
            var queryParameters = new RequestParams
            {
                Filter = "{\"name\":\"test\"}",
                SortBy = "name",
                SortOrder = "asc",
                Page = 1,
                PageSize = 10
            };

            var filter = Builders<TestDocument>.Filter.Regex(
                "name",
                new BsonRegularExpression("test", "i"));

            // Act
            await service.GetAllAsync(queryParameters);

            // Assert
            repositoryMock.Verify(
                r => r.FindAsync(
                    It.Is<FilterDefinition<TestDocument>>(f => RenderFilter(f) == RenderFilter(filter)
                    ),
                    It.IsAny<SortDefinition<TestDocument>>(),
                    1,
                    10),
                Times.Once);
        }

        [Test]
        public async Task GetAllAsync_CallsRepositoryWithoutInvalidPropertyOnTheFilter()
        {
            // Arrange
            var queryParameters = new RequestParams
            {
                Filter = "{\"size\":\"XXXL\"}",
                SortBy = "",
                SortOrder = "asc",
                Page = 1,
                PageSize = 10
            };

            var filter = Builders<TestDocument>.Filter.Empty;

            // Act
            await service.GetAllAsync(queryParameters);

            // Assert
            repositoryMock.Verify(
                r => r.FindAsync(
                    It.Is<FilterDefinition<TestDocument>>(f => RenderFilter(f) == RenderFilter(filter)
                    ),
                    It.IsAny<SortDefinition<TestDocument>>(),
                    1,
                    10),
                Times.Once);
        }

        [Test]
        public async Task GetAllAsync_CallsRepoWithCorrectListFilter()
        {
            // Arrange
            var queryParameters = new RequestParams
            {
                Filter = "{\"name\":[\"XXXL\", \"test\"]}",
                SortBy = "",
                SortOrder = "asc",
                Page = 1,
                PageSize = 10
            };

            var filter = Builders<TestDocument>.Filter.In("name", new List<string> { "XXXL", "test" });

            // Act
            await service.GetAllAsync(queryParameters);

            // Assert
            repositoryMock.Verify(
                r => r.FindAsync(
                    It.Is<FilterDefinition<TestDocument>>(f => RenderFilter(f) == RenderFilter(filter)
                    ),
                    It.IsAny<SortDefinition<TestDocument>>(),
                    1,
                    10),
                Times.Once);
        }


        private string RenderFilter(FilterDefinition<TestDocument> filter)
        {
            var result = filter.Render(
                BsonSerializer.SerializerRegistry.GetSerializer<TestDocument>(),
                BsonSerializer.SerializerRegistry).ToString();

            return result;
        }
    }
}