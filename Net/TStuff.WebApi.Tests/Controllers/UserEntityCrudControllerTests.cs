using Microsoft.AspNetCore.Mvc;
using Moq;
using TStuff.Logic.Services.Abstractions;
using TStuff.Model.Exceptions;
using TStuff.WebApi.Controllers;
using TStuff.WebApi.Tests.Model;

namespace TStuff.WebApi.Tests.Controllers
{
    [TestFixture]
    public class UserEntityCrudControllerTests
    {
        private Mock<IUserEntityService<TestUserEntity>> _mockService;
        private TestUserEntityCrudController _controller;

        [SetUp]
        public void Setup()
        {
            _mockService = new Mock<IUserEntityService<TestUserEntity>>();
            _controller = new TestUserEntityCrudController(_mockService.Object);
        }

        [Test]
        public async Task UpdateAsync_EntityExists_ReturnsOkResult()
        {
            // Arrange
            var id = "1";
            var entity = new TestUserEntity { Id = id, Name = "Test" };
            _mockService.Setup(s => s.GetByIdAsync(id)).ReturnsAsync(entity);
            _mockService.Setup(s => s.UpdateAsync(It.IsAny<TestUserEntity>())).Returns(Task.CompletedTask);

            // Act
            var result = await _controller.UpdateAsync(id, entity);

            // Assert
            Assert.IsInstanceOf<OkObjectResult>(result.Result);
            var okResult = result.Result as OkObjectResult;
            Assert.That(okResult.Value, Is.EqualTo(entity));
        }

        [Test]
        public async Task UpdateAsync_EntityNotFound_ReturnsNotFound()
        {
            // Arrange
            var id = "1";
            var entity = new TestUserEntity { Id = id, Name = "Test" };
            _mockService.Setup(s => s.GetByIdAsync(id)).ReturnsAsync((TestUserEntity)null);

            // Act
            var result = await _controller.UpdateAsync(id, entity);

            // Assert
            Assert.IsInstanceOf<NotFoundResult>(result.Result);
        }

        [Test]
        public async Task UpdateAsync_NotAuthorized_Returns401()
        {
            // Arrange
            var id = "1";
            var entity = new TestUserEntity { Id = id, Name = "Test" };
            _mockService.Setup(s => s.GetByIdAsync(id)).ReturnsAsync(entity);
            _mockService.Setup(s => s.UpdateAsync(It.IsAny<TestUserEntity>()))
                .ThrowsAsync(new NotAuthorizedException("Not authorized"));

            // Act
            var result = await _controller.UpdateAsync(id, entity);

            // Assert
            Assert.IsInstanceOf<UnauthorizedObjectResult>(result.Result);
        }

        [Test]
        public async Task DeleteAsync_EntityExists_ReturnsNoContent()
        {
            // Arrange
            var id = "1";
            var entity = new TestUserEntity { Id = id, Name = "Test" };
            _mockService.Setup(s => s.GetByIdAsync(id)).ReturnsAsync(entity);
            _mockService.Setup(s => s.DeleteAsync(It.IsAny<TestUserEntity>())).Returns(Task.CompletedTask);

            // Act
            var result = await _controller.DeleteAsync(id);

            // Assert
            Assert.IsInstanceOf<NoContentResult>(result);
        }

        [Test]
        public async Task DeleteAsync_EntityNotFound_ReturnsNotFound()
        {
            // Arrange
            var id = "1";
            _mockService.Setup(s => s.GetByIdAsync(id)).ReturnsAsync((TestUserEntity)null);

            // Act
            var result = await _controller.DeleteAsync(id);

            // Assert
            Assert.IsInstanceOf<NotFoundResult>(result);
        }

        [Test]
        public async Task DeleteAsync_NotAuthorized_Returns401()
        {
            // Arrange
            var id = "1";
            var entity = new TestUserEntity { Id = id, Name = "Test" };
            _mockService.Setup(s => s.GetByIdAsync(id)).ReturnsAsync(entity);
            _mockService.Setup(s => s.DeleteAsync(It.IsAny<TestUserEntity>()))
                .ThrowsAsync(new NotAuthorizedException("Not authorized"));

            // Act
            var result = await _controller.DeleteAsync(id);

            // Assert
            Assert.IsInstanceOf<UnauthorizedObjectResult>(result);
        }

        [Test]
        public async Task CreateAsync_ValidEntity_ReturnsCreatedAtRoute()
        {
            // Arrange
            var entity = new TestUserEntity { Name = "Test" };
            _mockService.Setup(s => s.AddAsync(It.IsAny<TestUserEntity>())).Returns(Task.CompletedTask);

            // Act
            var result = await _controller.CreateAsync(entity);

            // Assert
            Assert.IsInstanceOf<CreatedAtRouteResult>(result.Result);
            var createdAtRouteResult = result.Result as CreatedAtRouteResult;
            Assert.That(createdAtRouteResult.Value, Is.EqualTo(entity));
        }

        [Test]
        public async Task CreateAsync_NotAuthorized_Returns401()
        {
            // Arrange
            var entity = new TestUserEntity { Name = "Test" };
            _mockService.Setup(s => s.AddAsync(It.IsAny<TestUserEntity>()))
                .ThrowsAsync(new NotAuthorizedException("Not authorized"));

            // Act
            var result = await _controller.CreateAsync(entity);

            // Assert
            Assert.IsInstanceOf<UnauthorizedObjectResult>(result.Result);
        }
    }

    public class TestUserEntityCrudController : UserEntityCrudController<TestUserEntity>
    {
        public TestUserEntityCrudController(IUserEntityService<TestUserEntity> service) : base(service) { }
    }
}