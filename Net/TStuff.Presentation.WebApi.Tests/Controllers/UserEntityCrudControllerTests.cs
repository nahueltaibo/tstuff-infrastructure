using Microsoft.AspNetCore.Mvc;
using Moq;
using TStuff.Application.Abstractions.Services;
using TStuff.Domain.Exceptions;
using TStuff.Presentation.WebApi.Controllers;
using TStuff.Presentation.WebApi.Tests.Model;

namespace TStuff.Presentation.WebApi.Tests.Controllers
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
            Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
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
            Assert.That(result.Result, Is.InstanceOf<NotFoundResult>());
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
            Assert.That(result.Result, Is.InstanceOf<UnauthorizedResult>());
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
            Assert.That(result, Is.InstanceOf<NoContentResult>());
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
            Assert.That(result, Is.InstanceOf<NotFoundResult>());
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
            Assert.That(result, Is.InstanceOf<UnauthorizedResult>());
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
            Assert.That(result.Result, Is.InstanceOf<CreatedAtRouteResult>());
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
            Assert.That(result.Result, Is.InstanceOf<UnauthorizedResult>());
        }
    }

    public class TestUserEntityCrudController : UserEntityCrudController<TestUserEntity>
    {
        public TestUserEntityCrudController(IUserEntityService<TestUserEntity> service) : base(service) { }
    }
}