using Microsoft.AspNetCore.Mvc;
using Moq;
using TStuff.Logic.Abstractions.Operations;
using TStuff.Model.Data;
using TStuff.Model.Exceptions;
using TStuff.Model.Queries;
using TStuff.WebApi.Controllers;
using TStuff.WebApi.Tests.Model;

namespace TStuff.WebApi.Tests.Controllers
{
    [TestFixture]
    public class ReadOnlyControllerTests
    {
        private Mock<IReadOperation<TestEntity>> _mockReader = null!;
        private Mock<IQueryOperation<TestEntity>> _mockQuerier = null!;
        private TestReadOnlyController _controller = null!;

        [SetUp]
        public void Setup()
        {
            _mockReader = new Mock<IReadOperation<TestEntity>>();
            _mockQuerier = new Mock<IQueryOperation<TestEntity>>();
            _controller = new TestReadOnlyController(_mockReader.Object, _mockQuerier.Object);
        }

        [Test]
        public async Task GetByIdAsync_ValidId_ReturnsOkResult()
        {
            // Arrange
            var id = "test-id";
            var entity = new TestEntity { Id = id };
            _mockReader.Setup(r => r.GetByIdAsync(id))
                .ReturnsAsync(entity);

            // Act
            var result = await _controller.GetByIdAsync(id);

            // Assert
            Assert.That(result.Result, Is.TypeOf<OkObjectResult>());
            var okResult = result.Result as OkObjectResult;
            Assert.That(okResult!.Value, Is.EqualTo(entity));
            _mockReader.Verify(r => r.GetByIdAsync(id), Times.Once);
        }

        [Test]
        public async Task GetByIdAsync_NonExistingId_ReturnsNotFound()
        {
            // Arrange
            var id = "non-existing-id";
            _mockReader.Setup(r => r.GetByIdAsync(id))
                .ReturnsAsync((TestEntity?)null);

            // Act
            var result = await _controller.GetByIdAsync(id);

            // Assert
            Assert.That(result.Result, Is.TypeOf<NotFoundResult>());
            _mockReader.Verify(r => r.GetByIdAsync(id), Times.Once);
        }

        [Test]
        public async Task GetByIdAsync_EmptyId_ReturnsBadRequest()
        {
            // Arrange
            var id = string.Empty;

            // Act
            var result = await _controller.GetByIdAsync(id);

            // Assert
            Assert.That(result.Result, Is.TypeOf<BadRequestObjectResult>());
            var badRequestResult = result.Result as BadRequestObjectResult;
            Assert.That(badRequestResult!.Value, Is.EqualTo("id cannot be empty"));
            _mockReader.Verify(r => r.GetByIdAsync(It.IsAny<string>()), Times.Never);
        }

        [Test]
        public async Task GetByIdAsync_BadRequest_ReturnsBadRequestWithMessage()
        {
            // Arrange
            var id = "invalid-id";
            var errorMessage = "Invalid id format";
            _mockReader.Setup(r => r.GetByIdAsync(id))
                .ThrowsAsync(new BadRequestException(errorMessage));

            // Act
            var result = await _controller.GetByIdAsync(id);

            // Assert
            Assert.That(result.Result, Is.TypeOf<BadRequestObjectResult>());
            var badRequestResult = result.Result as BadRequestObjectResult;
            Assert.That(badRequestResult!.Value, Is.EqualTo(errorMessage));
        }

        [Test]
        public async Task GetAllAsync_ValidRequest_ReturnsOkResult()
        {
            // Arrange
            var queryParameters = new QueryParameters();
            var queryResponse = new QueryResponse<TestEntity>
            {
                Data = new List<TestEntity> { new() { Id = "1" }, new() { Id = "2" } },
                Metadata = new QueryResponseMetadata()
            };

            _mockQuerier.Setup(q => q.QueryAsync(queryParameters))
            .ReturnsAsync(queryResponse);

            // Act
            var result = await _controller.GetAllAsync(queryParameters);

            // Assert
            Assert.That(result.Result, Is.TypeOf<OkObjectResult>());
            var okResult = result.Result as OkObjectResult;
            var response = okResult!.Value as QueryResponse<TestEntity>;
            Assert.That(response, Is.Not.Null);
            Assert.That(response!.Data.Count(), Is.EqualTo(2));
            _mockQuerier.Verify(q => q.QueryAsync(queryParameters), Times.Once);
        }

        [Test]
        public async Task GetAllAsync_NullParameters_ReturnsOkResult()
        {
            // Arrange
            var queryResponse = new QueryResponse<TestEntity>
            {
                Data = new List<TestEntity> { new() { Id = "1" } },
                Metadata = new QueryResponseMetadata()
            };

            _mockQuerier.Setup(q => q.QueryAsync(null))
                .ReturnsAsync(queryResponse);

            // Act
            var result = await _controller.GetAllAsync(null);

            // Assert
            Assert.That(result.Result, Is.TypeOf<OkObjectResult>());
            var okResult = result.Result as OkObjectResult;
            var response = okResult!.Value as QueryResponse<TestEntity>;
            Assert.That(response, Is.Not.Null);
            Assert.That(response!.Data.Count(), Is.EqualTo(1));
            _mockQuerier.Verify(q => q.QueryAsync(null), Times.Once);
        }

        [Test]
        public async Task GetAllAsync_BadRequest_ReturnsBadRequestWithMessage()
        {
            // Arrange
            var queryParameters = new QueryParameters();
            var errorMessage = "Invalid query parameters";
            _mockQuerier.Setup(q => q.QueryAsync(queryParameters))
                .ThrowsAsync(new BadRequestException(errorMessage));

            // Act
            var result = await _controller.GetAllAsync(queryParameters);

            // Assert
            Assert.That(result.Result, Is.TypeOf<BadRequestObjectResult>());
            var badRequestResult = result.Result as BadRequestObjectResult;
            Assert.That(badRequestResult!.Value, Is.EqualTo(errorMessage));
        }

        private class TestReadOnlyController : ReadOnlyController<TestEntity>
        {
            public TestReadOnlyController(IReadOperation<TestEntity> reader, IQueryOperation<TestEntity> querier)
                : base(reader, querier)
            {
            }
        }
    }
}