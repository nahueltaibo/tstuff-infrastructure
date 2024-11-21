using Moq;
using TStuff.Data.Repositories.Abstractions;
using TStuff.Logic.EntityOperations;
using TStuff.Logic.Tests.Model;
using TStuff.Model.Exceptions;

namespace TStuff.Logic.Tests.EntityOperations;

public class EntityReaderServiceTests
{
    private Mock<IEntityQuery<TestEntity>> _queryMock;
    private Mock<IEntityFinder<TestEntity>> _finderMock;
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

        _queryMock = new Mock<IEntityQuery<TestEntity>>();
        _finderMock = new Mock<IEntityFinder<TestEntity>>();
        
        _queryMock.Setup(r => r.GetAll()).Returns(_testData);

        _service = new EntityReaderService<TestEntity>(_queryMock.Object, _finderMock.Object);
    }

    [Test]
    public void GetAll_ReturnsAllEntities()
    {
        // Act
        var result = _service.GetAll();

        // Assert
        Assert.That(result, Is.EqualTo(_testData));
        _queryMock.Verify(r => r.GetAll(), Times.Once);
    }

    [Test]
    public async Task GetByIdAsync_ExistingId_ReturnsEntity()
    {
        // Arrange
        var expectedEntity = _testData.First();
        _finderMock
            .Setup(r => r.GetByIdAsync("1"))
            .ReturnsAsync(expectedEntity);

        // Act
        var result = await _service.GetByIdAsync("1");

        // Assert
        Assert.That(result, Is.EqualTo(expectedEntity));
        _finderMock.Verify(r => r.GetByIdAsync("1"), Times.Once);
    }

    [Test]
    public async Task GetByIdAsync_NonExistingId_ReturnsNull()
    {
        // Arrange
        _finderMock
            .Setup(r => r.GetByIdAsync("999"))
            .ReturnsAsync((TestEntity?)null);

        // Act
        var result = await _service.GetByIdAsync("999");

        // Assert
        Assert.That(result, Is.Null);
        _finderMock.Verify(r => r.GetByIdAsync("999"), Times.Once);
    }
}
