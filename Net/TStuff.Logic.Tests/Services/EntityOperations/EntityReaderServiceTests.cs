using Moq;
using NUnit.Framework;
using TStuff.Data.Repositories.Abstractions;
using TStuff.Logic.Services.Abstractions;
using TStuff.Logic.Services.EntityOperations;
using TStuff.Model.Data;
using TStuff.Model.Exceptions;
using TStuff.Model.Queries;

namespace TStuff.Logic.Tests.Services.EntityOperations;

public class EntityReaderServiceTests
{
    private Mock<IReadOnlyRepository<TestEntity>> _repositoryMock;
    private Mock<IQueryStrategy<TestEntity>> _queryStrategyMock;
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
        _queryStrategyMock = new Mock<IQueryStrategy<TestEntity>>();

        _repositoryMock.Setup(r => r.GetAll()).Returns(_testData);
        _queryStrategyMock
            .Setup(q => q.ApplyQuery(It.IsAny<IQueryable<TestEntity>>(), It.IsAny<RequestParameters>()))
            .Returns((IQueryable<TestEntity> query, RequestParameters _) => query);

        _service = new EntityReaderService<TestEntity>(_repositoryMock.Object, _queryStrategyMock.Object);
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
        _repositoryMock.Setup(r => r.GetByIdAsync("1")).ReturnsAsync(expectedEntity);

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
        _repositoryMock.Setup(r => r.GetByIdAsync("999")).ReturnsAsync((TestEntity?)null);

        // Act & Assert
        var ex = Assert.ThrowsAsync<NotFoundException>(() => _service.GetByIdAsync("999"));
        Assert.That(ex!.Message, Is.EqualTo("TestEntity with ID 999 not found"));
        _repositoryMock.Verify(r => r.GetByIdAsync("999"), Times.Once);
    }

    [Test]
    public async Task GetAllAsync_WithDefaultParameters_ReturnsAllEntities()
    {
        // Act
        var result = await _service.GetAllAsync();

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.Data, Is.EqualTo(_testData.ToList()));
            Assert.That(result.Metadata.TotalItems, Is.EqualTo(3));
            Assert.That(result.Metadata.Page, Is.EqualTo(RequestParameters.DefaultPage));
            Assert.That(result.Metadata.PageSize, Is.EqualTo(RequestParameters.DefaultPageSize));
            Assert.That(result.Metadata.TotalPages, Is.EqualTo(1));
        });

        _repositoryMock.Verify(r => r.GetAll(), Times.Once);
        _queryStrategyMock.Verify(
            q => q.ApplyQuery(It.IsAny<IQueryable<TestEntity>>(), It.IsAny<RequestParameters>()),
            Times.Once);
    }

    [Test]
    public async Task GetAllAsync_WithCustomParameters_AppliesQueryStrategy()
    {
        // Arrange
        var parameters = new RequestParameters { Page = 2, PageSize = 1 };

        _queryStrategyMock
            .Setup(q => q.ApplyQuery(It.IsAny<IQueryable<TestEntity>>(), parameters))
            .Returns(_testData.Take(1));

        // Act
        var result = await _service.GetAllAsync(parameters);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.Data.Count, Is.EqualTo(1));
            Assert.That(result.Metadata.Page, Is.EqualTo(2));
            Assert.That(result.Metadata.PageSize, Is.EqualTo(1));
            Assert.That(result.Metadata.TotalItems, Is.EqualTo(1));
            Assert.That(result.Metadata.TotalPages, Is.EqualTo(1));
        });

        _queryStrategyMock.Verify(
            q => q.ApplyQuery(It.IsAny<IQueryable<TestEntity>>(), parameters),
            Times.Once);
    }
}

public class TestEntity : Entity
{
    public string Name { get; set; } = string.Empty;
}