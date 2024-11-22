using Moq;
using TStuff.Data.Repositories.Abstractions;
using TStuff.Logic.Abstractions.Operations;
using TStuff.Logic.EntityOperations;
using TStuff.Logic.Tests.Model;
using TStuff.Model.Exceptions;

namespace TStuff.Logic.Tests.EntityOperations;

public class EntityUpdaterServiceTests
{
    private Mock<IUpdateRepository<TestEntity>> _modifierMock;
    private Mock<IGetRepository<TestEntity>> _finderMock;
    private Mock<IValidateOperation<TestEntity>> _validatorMock;
    private UpdateOperation<TestEntity> _service;
    private TestEntity _testEntity;
    private List<TestEntity> _testEntities;

    [SetUp]
    public void Setup()
    {
        _testEntity = new TestEntity { Id = "1", Name = "Test 1" };
        _testEntities = new List<TestEntity>
        {
            _testEntity,
            new() { Id = "2", Name = "Test 2" },
            new() { Id = "3", Name = "Test 3" }
        };

        _modifierMock = new Mock<IUpdateRepository<TestEntity>>();
        _finderMock = new Mock<IGetRepository<TestEntity>>();
        _validatorMock = new Mock<IValidateOperation<TestEntity>>();

        _finderMock.Setup(f => f.GetByIdAsync(_testEntity.Id))
            .ReturnsAsync(_testEntity);

        _validatorMock.Setup(v => v.ValidateAsync(It.IsAny<TestEntity>()))
            .Returns(Task.CompletedTask);
        _validatorMock.Setup(v => v.ValidateRangeAsync(It.IsAny<IEnumerable<TestEntity>>()))
            .Returns(Task.CompletedTask);

        // Setup finder to return existing entities for the test collection
        foreach (var entity in _testEntities)
        {
            _finderMock.Setup(f => f.GetByIdAsync(entity.Id))
                .ReturnsAsync(entity);
        }

        _service = new UpdateOperation<TestEntity>(_modifierMock.Object, _finderMock.Object, _validatorMock.Object);
    }

    [Test]
    public async Task UpdateAsync_ValidEntity_ValidatesAndUpdates()
    {
        // Act
        await _service.UpdateAsync(_testEntity);

        // Assert
        _validatorMock.Verify(v => v.ValidateAsync(_testEntity), Times.Once);
        _modifierMock.Verify(m => m.UpdateAsync(_testEntity), Times.Once);
    }

    [Test]
    public async Task UpdateRangeAsync_ValidEntities_ValidatesAndUpdates()
    {
        // Act
        await _service.UpdateRangeAsync(_testEntities);

        // Assert
        _validatorMock.Verify(v => v.ValidateRangeAsync(_testEntities), Times.Once);
        foreach (var entity in _testEntities)
        {
            _modifierMock.Verify(m => m.UpdateAsync(entity), Times.Once);
        }
    }

    [Test]
    public void UpdateAsync_ValidationFails_ThrowsException()
    {
        // Arrange
        _validatorMock
            .Setup(v => v.ValidateAsync(_testEntity))
            .ThrowsAsync(new ValidationException("Validation failed"));

        // Act & Assert
        Assert.ThrowsAsync<ValidationException>(() => _service.UpdateAsync(_testEntity));
        _modifierMock.Verify(m => m.UpdateAsync(_testEntity), Times.Never);
    }

    [Test]
    public void UpdateRangeAsync_ValidationFails_ThrowsException()
    {
        // Arrange
        _validatorMock
            .Setup(v => v.ValidateRangeAsync(_testEntities))
            .ThrowsAsync(new ValidationException("Validation failed"));

        // Act & Assert
        Assert.ThrowsAsync<ValidationException>(() => _service.UpdateRangeAsync(_testEntities));
        _modifierMock.Verify(m => m.UpdateAsync(It.IsAny<TestEntity>()), Times.Never);
    }

    [Test]
    public void UpdateAsync_NullEntity_ThrowsBadRequestException()
    {
        // Act & Assert
        var ex = Assert.ThrowsAsync<BadRequestException>(() => _service.UpdateAsync(null!));
        Assert.That(ex!.Message, Is.EqualTo("TestEntity cannot be null"));
    }

    [Test]
    public void UpdateAsync_EmptyId_ThrowsBadRequestException()
    {
        // Arrange
        var entityWithEmptyId = new TestEntity { Id = string.Empty };

        // Act & Assert
        var ex = Assert.ThrowsAsync<BadRequestException>(() => _service.UpdateAsync(entityWithEmptyId));
        Assert.That(ex!.Message, Is.EqualTo("TestEntity ID cannot be empty"));
    }

    [Test]
    public void UpdateAsync_NonExistingEntity_ThrowsNotFoundException()
    {
        // Arrange
        var nonExistingEntity = new TestEntity { Id = "999" };
        _finderMock.Setup(f => f.GetByIdAsync("999"))
            .ReturnsAsync((TestEntity?)null);

        // Act & Assert
        var ex = Assert.ThrowsAsync<NotFoundException>(() => _service.UpdateAsync(nonExistingEntity));
        Assert.That(ex!.Message, Is.EqualTo("TestEntity with ID 999 not found"));
    }

    [Test]
    public void UpdateRangeAsync_NullCollection_ThrowsBadRequestException()
    {
        // Act & Assert
        var ex = Assert.ThrowsAsync<BadRequestException>(() => _service.UpdateRangeAsync(null!));
        Assert.That(ex!.Message, Is.EqualTo("TestEntity collection cannot be null"));
    }

    [Test]
    public void UpdateRangeAsync_EntityWithEmptyId_ThrowsBadRequestException()
    {
        // Arrange
        var entities = new List<TestEntity>
        {
            new() { Id = "1" },
            new() { Id = string.Empty }
        };

        // Act & Assert
        var ex = Assert.ThrowsAsync<BadRequestException>(() => _service.UpdateRangeAsync(entities));
        Assert.That(ex!.Message, Is.EqualTo("TestEntity ID cannot be empty"));
    }

    [Test]
    public void UpdateRangeAsync_NonExistingEntity_ThrowsNotFoundException()
    {
        // Arrange
        var entities = new List<TestEntity>
        {
            new() { Id = "1" },
            new() { Id = "999" }
        };

        _finderMock.Setup(f => f.GetByIdAsync("999"))
            .ReturnsAsync((TestEntity?)null);

        // Act & Assert
        var ex = Assert.ThrowsAsync<NotFoundException>(() => _service.UpdateRangeAsync(entities));
        Assert.That(ex!.Message, Is.EqualTo("TestEntity with ID 999 not found"));
    }
}