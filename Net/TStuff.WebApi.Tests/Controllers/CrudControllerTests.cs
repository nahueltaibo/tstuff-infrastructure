using Microsoft.AspNetCore.Mvc;
using Moq;
using TStuff.Model.Data;
using TStuff.Model.Exceptions;
using TStuff.WebApi.Controllers;
using TStuff.WebApi.Tests.Model;
using System.Runtime.CompilerServices;
using System.Threading;
using TStuff.Logic.Abstractions.Operations;

[assembly: InternalsVisibleTo("DynamicProxyGenAssembly2")]
namespace TStuff.WebApi.Tests.Controllers
{
    [TestFixture]
    public class CrudControllerTests
    {
        private Mock<IReadOperation<TestEntity>> _mockReader = null!;
        private Mock<ICreateOperation<TestEntity>> _mockCreator = null!;
        private Mock<IUpdateOperation<TestEntity>> _mockUpdater = null!;
        private Mock<IDeleteOperation<TestEntity>> _mockDeleter = null!;
        private Mock<IValidateOperation<TestEntity>> _mockValidator = null!;
        private Mock<IQueryOperation<TestEntity>> _mockQuerier = null!;
        private TestCrudController _controller = null!;

        [SetUp]
        public void Setup()
        {
            _mockReader = new Mock<IReadOperation<TestEntity>>();
            _mockCreator = new Mock<ICreateOperation<TestEntity>>();
            _mockUpdater = new Mock<IUpdateOperation<TestEntity>>();
            _mockDeleter = new Mock<IDeleteOperation<TestEntity>>();
            _mockValidator = new Mock<IValidateOperation<TestEntity>>();
            _mockQuerier = new Mock<IQueryOperation<TestEntity>>();

            _controller = new TestCrudController(
                _mockReader.Object,
                _mockCreator.Object,
                _mockUpdater.Object,
                _mockDeleter.Object,
                _mockValidator.Object,
                _mockQuerier.Object
            );
        }

        [Test]
        public async Task CreateAsync_ValidEntity_ReturnsCreatedAtRouteResult()
        {
            // Arrange
            var entity = new TestEntity { Id = "test-id" };
            _mockCreator.Setup(c => c.CreateAsync(entity, default))
                .ReturnsAsync(entity);

            // Act
            var result = await _controller.CreateAsync(entity);

            // Assert
            Assert.That(result.Result, Is.TypeOf<CreatedAtRouteResult>());
            var createdResult = result.Result as CreatedAtRouteResult;
            Assert.That(createdResult!.Value, Is.EqualTo(entity));
            Assert.That(createdResult.RouteValues!["id"], Is.EqualTo(entity.Id));
            _mockCreator.Verify(c => c.CreateAsync(entity, default), Times.Once);
        }

        [Test]
        public async Task UpdateAsync_ExistingEntity_ReturnsOkResult()
        {
            // Arrange
            var id = "test-id";
            var existingEntity = new TestEntity { Id = id };
            var updatedEntity = new TestEntity { Id = id };

            _mockReader.Setup(r => r.GetByIdAsync(id))
                .ReturnsAsync(existingEntity);
            _mockUpdater.Setup(u => u.UpdateAsync(updatedEntity, default))
                .ReturnsAsync(updatedEntity);

            // Act
            var result = await _controller.UpdateAsync(id, updatedEntity);

            // Assert
            Assert.That(result.Result, Is.TypeOf<OkObjectResult>());
            var okResult = result.Result as OkObjectResult;
            Assert.That(okResult!.Value, Is.EqualTo(updatedEntity));
            _mockUpdater.Verify(u => u.UpdateAsync(updatedEntity, default), Times.Once);
        }

        [Test]
        public void UpdateAsync_NonExistingEntity_ThrowsNotFoundException()
        {
            // Arrange
            var id = "non-existing-id";
            var entity = new TestEntity { Id = id };

            _mockReader.Setup(r => r.GetByIdAsync(id))
                .ReturnsAsync((TestEntity?)null);

            // Act & Assert
            var exception = Assert.ThrowsAsync<NotFoundException>(
                async () => await _controller.UpdateAsync(id, entity)
            );
            Assert.That(exception!.Message, Is.EqualTo($"Entity with id {id} not found"));
        }

        [Test]
        public async Task DeleteAsync_ExistingEntity_ReturnsNoContent()
        {
            // Arrange
            var id = "test-id";
            var existingEntity = new TestEntity { Id = id };

            _mockReader.Setup(r => r.GetByIdAsync(id))
                .ReturnsAsync(existingEntity);
            _mockDeleter.Setup(d => d.DeleteAsync(existingEntity, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            // Act
            var result = await _controller.DeleteAsync(id);

            // Assert
            Assert.That(result, Is.TypeOf<NoContentResult>());
            _mockDeleter.Verify(d => d.DeleteAsync(existingEntity, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Test]
        public void DeleteAsync_NonExistingEntity_ThrowsNotFoundException()
        {
            // Arrange
            var id = "non-existing-id";

            _mockReader.Setup(r => r.GetByIdAsync(id))
                .ReturnsAsync((TestEntity?)null);

            // Act & Assert
            var exception = Assert.ThrowsAsync<NotFoundException>(
                async () => await _controller.DeleteAsync(id)
            );
            Assert.That(exception!.Message, Is.EqualTo($"Entity with id {id} not found"));
        }

        private class TestCrudController : CrudController<TestEntity>
        {
            public TestCrudController(
                IReadOperation<TestEntity> reader,
                ICreateOperation<TestEntity> creator,
                IUpdateOperation<TestEntity> updater,
                IDeleteOperation<TestEntity> deleter,
                IValidateOperation<TestEntity> validator,
                IQueryOperation<TestEntity> querier)
                : base(reader, creator, updater, deleter, validator, querier)
            {
            }
        }
    }
}