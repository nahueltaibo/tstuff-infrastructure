using Moq;
using NUnit.Framework;
using TStuff.Data.Repositories.Abstractions;
using TStuff.Logic.Services.EntityOperations;
using TStuff.Logic.Tests.Model;
using TStuff.Model.Data;
using TStuff.Model.Exceptions;
using Moq.Language.Flow;

namespace TStuff.Logic.Tests.Services.EntityOperations;

public class EntityReaderServiceTests
{
    private Mock<IReadOnlyRepository<TestEntity>> _repositoryMock;
    private EntityReaderService<TestEntity> _service;
    private IQueryable<TestEntity> _testData;

    [SetUp]
    public void Setup()
    {
        _testData = new List<TestEntity>
        {
            new() { Id = "1", Name = "Test 1" },
            new() { Id = "2", Name = "Test 2" },
            new() { Id = "3", Name = "Test 3" }
        }.AsQueryable();

        _repositoryMock = new Mock<IReadOnlyRepository<TestEntity>>();
        _repositoryMock.Setup(r => r.GetAll()).Returns(_testData);

        _service = new EntityReaderService<TestEntity>(_repositoryMock.Object);
    }

    [Test]
    public void GetAll_ReturnsAllEntities()
    {
        // Act
        var result = _service.GetAll();

        // Assert
        Assert.That(result, Is.EqualTo(_testData));
        _repositoryMock.Verify(r => r.GetAll(), Times.Once);
    }

    [Test]
    public async Task GetByIdAsync_ExistingId_ReturnsEntity()
    {
        // Arrange
        var expectedEntity = _testData.First();
        _repositoryMock
            .Setup(r => r.GetByIdAsync("1"))
            .Returns(Task.FromResult<TestEntity?>(expectedEntity));

        // Act
        var result = await _service.GetByIdAsync("1");

        // Assert
        Assert.That(result, Is.EqualTo(expectedEntity));
        _repositoryMock.Verify(r => r.GetByIdAsync("1"), Times.Once);
    }

    [Test]
    public void GetByIdAsync_NonExistingId_ThrowsNotFoundException()
    {
        // Arrange
        _repositoryMock
            .Setup(r => r.GetByIdAsync("999"))
            .Returns(Task.FromResult<TestEntity?>(null));

        // Act & Assert
        var ex = Assert.ThrowsAsync<NotFoundException>(() => _service.GetByIdAsync("999"));
        Assert.That(ex!.Message, Is.EqualTo("TestEntity with ID 999 not found"));
        _repositoryMock.Verify(r => r.GetByIdAsync("999"), Times.Once);
    }
}
