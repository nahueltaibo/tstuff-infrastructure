using Moq;
using TStuff.Data.Repositories.Abstractions;
using TStuff.Logic.Services.Abstractions;
using TStuff.Logic.EntityOperations;
using TStuff.Logic.Tests.Model;
using TStuff.Model.Exceptions;
using TStuff.Model.Data;

namespace TStuff.Logic.Tests.EntityOperations;

public class EntityCreatorServiceTests
{
    private Mock<IEntityInserter<TestEntity>> _inserterMock;
    private Mock<IEntityValidator<TestEntity>> _validatorMock;
    private EntityCreatorService<TestEntity> _service;
    private TestEntity _testEntity;
    private List<TestEntity> _testEntities;

    [SetUp]
    public void Setup()
    {
        _testEntity = new TestEntity { Id = "1", Name = "Test 1" };
        _testEntities = new List<TestEntity>
        {
            _testEntity,
            new TestEntity { Id = "2", Name = "Test 2" },
            new TestEntity { Id = "3", Name = "Test 3" }
        };

        _inserterMock = new Mock<IEntityInserter<TestEntity>>();
        _validatorMock = new Mock<IEntityValidator<TestEntity>>();

        _validatorMock.Setup(v => v.ValidateAsync(It.IsAny<TestEntity>()))
            .Returns(Task.CompletedTask);
        _validatorMock.Setup(v => v.ValidateRangeAsync(It.IsAny<IEnumerable<TestEntity>>()))
            .Returns(Task.CompletedTask);

        _service = new EntityCreatorService<TestEntity>(_inserterMock.Object, _validatorMock.Object);
    }

    [Test]
    public async Task CreateAsync_ValidEntity_ValidatesAndAddsToRepository()
    {
        // Act
        await _service.CreateAsync(_testEntity);

        // Assert
        _validatorMock.Verify(v => v.ValidateAsync(_testEntity), Times.Once);
        _inserterMock.Verify(r => r.AddAsync(_testEntity), Times.Once);
    }

    [Test]
    public async Task CreateRangeAsync_ValidEntities_ValidatesAndAddsToRepository()
    {
        // Act
        await _service.CreateRangeAsync(_testEntities);

        // Assert
        _validatorMock.Verify(v => v.ValidateRangeAsync(_testEntities), Times.Once);
        foreach (var entity in _testEntities)
        {
            _inserterMock.Verify(r => r.AddAsync(entity), Times.Once);
        }
    }

    [Test]
    public void CreateAsync_ValidationFails_ThrowsException()
    {
        // Arrange
        _validatorMock
            .Setup(v => v.ValidateAsync(_testEntity))
            .ThrowsAsync(new ValidationException("Validation failed"));

        // Act & Assert
        Assert.ThrowsAsync<ValidationException>(() => _service.CreateAsync(_testEntity));
        _inserterMock.Verify(r => r.AddAsync(_testEntity), Times.Never);
    }

    [Test]
    public void CreateRangeAsync_ValidationFails_ThrowsException()
    {
        // Arrange
        _validatorMock
            .Setup(v => v.ValidateRangeAsync(_testEntities))
            .ThrowsAsync(new ValidationException("Validation failed"));

        // Act & Assert
        Assert.ThrowsAsync<ValidationException>(() => _service.CreateRangeAsync(_testEntities));
        _inserterMock.Verify(r => r.AddAsync(It.IsAny<TestEntity>()), Times.Never);
    }
}