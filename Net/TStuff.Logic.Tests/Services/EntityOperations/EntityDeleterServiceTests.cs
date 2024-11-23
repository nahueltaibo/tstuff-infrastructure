using Moq;
using NUnit.Framework;
using TStuff.Data.Repositories.Abstractions;
using TStuff.Logic.Services.EntityOperations;
using TStuff.Logic.Tests.Model;
using TStuff.Model.Data;
using TStuff.Model.Exceptions;

namespace TStuff.Logic.Tests.Services.EntityOperations;

public class EntityDeleterServiceTests
{
    private Mock<IRepository<TestEntity>> _repositoryMock;
    private EntityDeleterService<TestEntity> _service;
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

        // Setup repository to return entity when GetByIdAsync is called
        _repositoryMock.Setup(r => r.GetByIdAsync(_testEntity.Id))
            .ReturnsAsync(_testEntity);

        // Setup repository to return entities when GetByIdsAsync is called
        _repositoryMock.Setup(r => r.GetByIdsAsync(It.IsAny<IEnumerable<string>>()))
            .ReturnsAsync(_testEntities);

        _service = new EntityDeleterService<TestEntity>(_repositoryMock.Object);
    }

    [Test]
    public async Task DeleteAsync_ExistingEntity_DeletesFromRepository()
    {
        // Act
        await _service.DeleteAsync(_testEntity);

        // Assert
        _repositoryMock.Verify(r => r.DeleteAsync(_testEntity), Times.Once);
    }

    [Test]
    public async Task DeleteRangeAsync_ExistingEntities_DeletesFromRepository()
    {
        // Act
        await _service.DeleteRangeAsync(_testEntities);

        // Assert
        _repositoryMock.Verify(r => r.DeleteRangeAsync(_testEntities), Times.Once);
    }

    [Test]
    public void DeleteAsync_NullEntity_ThrowsBadRequestException()
    {
        // Act & Assert
        var ex = Assert.ThrowsAsync<BadRequestException>(() => _service.DeleteAsync(null!));
        Assert.That(ex!.Message, Is.EqualTo("TestEntity cannot be null"));
    }

    [Test]
    public void DeleteAsync_EmptyId_ThrowsBadRequestException()
    {
        // Arrange
        var entityWithEmptyId = new TestEntity { Id = string.Empty };

        // Act & Assert
        var ex = Assert.ThrowsAsync<BadRequestException>(() => _service.DeleteAsync(entityWithEmptyId));
        Assert.That(ex!.Message, Is.EqualTo("TestEntity ID cannot be empty"));
    }

    [Test]
    public void DeleteAsync_NonExistingEntity_ThrowsNotFoundException()
    {
        // Arrange
        var nonExistingEntity = new TestEntity { Id = "999" };
        _repositoryMock.Setup(r => r.GetByIdAsync("999")).ReturnsAsync((TestEntity?)null);

        // Act & Assert
        var ex = Assert.ThrowsAsync<NotFoundException>(() => _service.DeleteAsync(nonExistingEntity));
        Assert.That(ex!.Message, Is.EqualTo("TestEntity with ID 999 not found"));
    }

    [Test]
    public void DeleteRangeAsync_NullCollection_ThrowsBadRequestException()
    {
        // Act & Assert
        var ex = Assert.ThrowsAsync<BadRequestException>(() => _service.DeleteRangeAsync(null!));
        Assert.That(ex!.Message, Is.EqualTo("TestEntity collection cannot be null"));
    }

    [Test]
    public void DeleteRangeAsync_EmptyCollection_ThrowsBadRequestException()
    {
        // Act & Assert
        var ex = Assert.ThrowsAsync<BadRequestException>(() => _service.DeleteRangeAsync(new List<TestEntity>()));
        Assert.That(ex!.Message, Is.EqualTo("TestEntity collection cannot be empty"));
    }

    [Test]
    public void DeleteRangeAsync_NonExistingEntities_ThrowsNotFoundException()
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
        var ex = Assert.ThrowsAsync<NotFoundException>(() => _service.DeleteRangeAsync(nonExistingEntities));
        Assert.That(ex!.Message, Is.EqualTo("One or more TestEntitys with IDs [999, 888] not found"));
    }
}