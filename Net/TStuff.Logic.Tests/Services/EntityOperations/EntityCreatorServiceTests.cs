using Moq;
using TStuff.Data.Repositories.Abstractions;
using TStuff.Logic.Services.Abstractions;
using TStuff.Logic.Services.EntityOperations;
using TStuff.Logic.Tests.Model;
using TStuff.Model.Exceptions;

namespace TStuff.Logic.Tests.Services.EntityOperations;

public class EntityCreatorServiceTests
{
    private Mock<IRepository<TestEntity>> _repositoryMock;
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

        _repositoryMock = new Mock<IRepository<TestEntity>>();
        _validatorMock = new Mock<IEntityValidator<TestEntity>>();
        
        _validatorMock.Setup(v => v.ValidateAsync(It.IsAny<TestEntity>()))
            .Returns(Task.CompletedTask);
        _validatorMock.Setup(v => v.ValidateRangeAsync(It.IsAny<IEnumerable<TestEntity>>()))
            .Returns(Task.CompletedTask);
        
        _service = new EntityCreatorService<TestEntity>(_repositoryMock.Object, _validatorMock.Object);
    }

    [Test]
    public async Task AddAsync_ValidEntity_ValidatesAndAddsToRepository()
    {
        // Act
        await _service.AddAsync(_testEntity);

        // Assert
        _validatorMock.Verify(v => v.ValidateAsync(_testEntity), Times.Once);
        _repositoryMock.Verify(r => r.AddAsync(_testEntity), Times.Once);
    }

    [Test]
    public async Task AddRangeAsync_ValidEntities_ValidatesAndAddsToRepository()
    {
        // Act
        await _service.AddRangeAsync(_testEntities);

        // Assert
        _validatorMock.Verify(v => v.ValidateRangeAsync(_testEntities), Times.Once);
        _repositoryMock.Verify(r => r.AddRangeAsync(_testEntities), Times.Once);
    }

    [Test]
    public void AddAsync_ValidationFails_ThrowsException()
    {
        // Arrange
        _validatorMock
            .Setup(v => v.ValidateAsync(_testEntity))
            .ThrowsAsync(new ValidationException("Validation failed"));

        // Act & Assert
        Assert.ThrowsAsync<ValidationException>(() => _service.AddAsync(_testEntity));
        _repositoryMock.Verify(r => r.AddAsync(_testEntity), Times.Never);
    }

    [Test]
    public void AddRangeAsync_ValidationFails_ThrowsException()
    {
        // Arrange
        _validatorMock
            .Setup(v => v.ValidateRangeAsync(_testEntities))
            .ThrowsAsync(new ValidationException("Validation failed"));

        // Act & Assert
        Assert.ThrowsAsync<ValidationException>(() => _service.AddRangeAsync(_testEntities));
        _repositoryMock.Verify(r => r.AddRangeAsync(_testEntities), Times.Never);
    }
} 