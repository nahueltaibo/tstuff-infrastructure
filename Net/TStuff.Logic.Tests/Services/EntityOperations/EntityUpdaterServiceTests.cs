using Moq;
using NUnit.Framework;
using TStuff.Data.Repositories.Abstractions;
using TStuff.Logic.Services.Abstractions;
using TStuff.Logic.Services.EntityOperations;
using TStuff.Model.Data;
using TStuff.Model.Exceptions;

namespace TStuff.Logic.Tests.Services.EntityOperations;

public class EntityUpdaterServiceTests
{
    private Mock<IRepository<TestEntity>> _repositoryMock;
    private Mock<IEntityValidator<TestEntity>> _validatorMock;
    private EntityUpdaterService<TestEntity> _service;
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

        _repositoryMock = new Mock<IRepository<TestEntity>>();
        _validatorMock = new Mock<IEntityValidator<TestEntity>>();
        
        _repositoryMock.Setup(r => r.GetByIdAsync(_testEntity.Id))
            .ReturnsAsync(_testEntity);
        
        _repositoryMock.Setup(r => r.GetByIdsAsync(It.IsAny<IEnumerable<string>>()))
            .ReturnsAsync(_testEntities);

        _service = new EntityUpdaterService<TestEntity>(_repositoryMock.Object, _validatorMock.Object);
    }

    [Test]
    public async Task UpdateAsync_ValidEntity_ValidatesAndUpdatesInRepository()
    {
        // Act
        await _service.UpdateAsync(_testEntity);

        // Assert
        _validatorMock.Verify(v => v.ValidateAsync(_testEntity), Times.Once);
        _repositoryMock.Verify(r => r.UpdateAsync(_testEntity), Times.Once);
    }

    [Test]
    public async Task UpdateRangeAsync_ValidEntities_ValidatesAndUpdatesInRepository()
    {
        // Act
        await _service.UpdateRangeAsync(_testEntities);

        // Assert
        _validatorMock.Verify(v => v.ValidateRangeAsync(_testEntities), Times.Once);
        _repositoryMock.Verify(r => r.UpdateRangeAsync(_testEntities), Times.Once);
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
        _repositoryMock.Verify(r => r.UpdateAsync(_testEntity), Times.Never);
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
        _repositoryMock.Verify(r => r.UpdateRangeAsync(_testEntities), Times.Never);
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
        _repositoryMock.Setup(r => r.GetByIdAsync("999")).ReturnsAsync((TestEntity?)null);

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
    public void UpdateRangeAsync_EmptyCollection_ThrowsBadRequestException()
    {
        // Act & Assert
        var ex = Assert.ThrowsAsync<BadRequestException>(() => _service.UpdateRangeAsync(new List<TestEntity>()));
        Assert.That(ex!.Message, Is.EqualTo("TestEntity collection cannot be empty"));
    }

    [Test]
    public void UpdateRangeAsync_NonExistingEntities_ThrowsNotFoundException()
    {
        // Arrange
        var nonExistingEntities = new List<TestEntity>
        {
            new() { Id = "999" },
            new() { Id = "888" }
        };
        _repositoryMock.Setup(r => r.GetByIdsAsync(It.IsAny<IEnumerable<string>>()))
            .ReturnsAsync(new List<TestEntity>());

        // Act & Assert
        var ex = Assert.ThrowsAsync<NotFoundException>(() => _service.UpdateRangeAsync(nonExistingEntities));
        Assert.That(ex!.Message, Is.EqualTo("One or more TestEntitys with IDs [999, 888] not found"));
    }
} 