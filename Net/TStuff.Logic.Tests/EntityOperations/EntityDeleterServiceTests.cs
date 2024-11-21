using Moq;
using TStuff.Data.Repositories.Abstractions;
using TStuff.Logic.EntityOperations;
using TStuff.Logic.Tests.Model;
using TStuff.Model.Exceptions;

namespace TStuff.Logic.Tests.EntityOperations;

public class EntityDeleterServiceTests
{
    private Mock<IEntityRemover<TestEntity>> _removerMock;
    private Mock<IEntityFinder<TestEntity>> _finderMock;
    private EntityDeleterService<TestEntity> _service;
    private TestEntity _testEntity;

    [SetUp]
    public void Setup()
    {
        _testEntity = new TestEntity { Id = "1", Name = "Test 1" };

        _removerMock = new Mock<IEntityRemover<TestEntity>>();
        _finderMock = new Mock<IEntityFinder<TestEntity>>();

        // Setup finder to return entity when GetByIdAsync is called
        _finderMock.Setup(f => f.GetByIdAsync(_testEntity.Id))
            .ReturnsAsync(_testEntity);

        _service = new EntityDeleterService<TestEntity>(_removerMock.Object, _finderMock.Object);
    }

    [Test]
    public async Task DeleteAsync_ExistingEntity_DeletesFromRepository()
    {
        // Act
        await _service.DeleteAsync(_testEntity);

        // Assert
        _finderMock.Verify(f => f.GetByIdAsync(_testEntity.Id), Times.Once);
        _removerMock.Verify(r => r.DeleteAsync(_testEntity), Times.Once);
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
        _finderMock.Setup(f => f.GetByIdAsync("999"))
            .ReturnsAsync((TestEntity?)null);

        // Act & Assert
        var ex = Assert.ThrowsAsync<NotFoundException>(() => _service.DeleteAsync(nonExistingEntity));
        Assert.That(ex!.Message, Is.EqualTo("TestEntity with ID 999 not found"));
    }
}