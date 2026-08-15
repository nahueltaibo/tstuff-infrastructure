using Microsoft.AspNetCore.Mvc;
using Moq;
using TStuff.Application.Abstractions.Services;
using TStuff.Domain.Exceptions;
using TStuff.Domain.Queries;
using TStuff.Presentation.WebApi.Controllers;
using TStuff.Presentation.WebApi.Tests.Model;

namespace TStuff.Presentation.WebApi.Tests.Controllers
{
    [TestFixture]
    public class UserEntityReadOnlyControllerTests
    {
        private Mock<IUserEntityReadOnlyService<TestUserEntity>> _mockService;
        private TestUserEntityReadOnlyController _controller;

        [SetUp]
        public void Setup()
        {
            _mockService = new Mock<IUserEntityReadOnlyService<TestUserEntity>>();
            _controller = new TestUserEntityReadOnlyController(_mockService.Object);
        }

        [Test]
        public async Task GetAllAsync_ServiceThrowsBadRequestException_ReturnsBadRequestWithMessage()
        {
            // Arrange
            const string message = "Invalid sort property 'DoesNotExist'.";
            _mockService.Setup(s => s.GetAllAsync(It.IsAny<QueryParameters?>()))
                .ThrowsAsync(new BadRequestException(message));

            // Act
            var result = await _controller.GetAllAsync(new QueryParameters());

            // Assert
            Assert.That(result.Result, Is.InstanceOf<BadRequestObjectResult>());
            var badRequestResult = result.Result as BadRequestObjectResult;
            Assert.That(badRequestResult.Value, Is.EqualTo(message));
        }

        [Test]
        public async Task GetAllAsync_ServiceReturnsData_ReturnsOkResult()
        {
            // Arrange
            var entity = new TestUserEntity { Id = "1", Name = "Test" };
            var response = new QueryResponse<TestUserEntity> { Data = new[] { entity } };
            _mockService.Setup(s => s.GetAllAsync(It.IsAny<QueryParameters?>()))
                .ReturnsAsync(response);

            // Act
            var result = await _controller.GetAllAsync();

            // Assert
            Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
            var okResult = result.Result as OkObjectResult;
            Assert.That(okResult.Value, Is.EqualTo(response));
        }
    }

    public class TestUserEntityReadOnlyController : UserEntityReadOnlyController<TestUserEntity>
    {
        public TestUserEntityReadOnlyController(IUserEntityReadOnlyService<TestUserEntity> service) : base(service) { }
    }
}
