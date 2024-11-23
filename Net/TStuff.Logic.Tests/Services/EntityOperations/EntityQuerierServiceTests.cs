using Moq;
using TStuff.Data.Repositories.Abstractions;
using TStuff.Logic.Services.EntityOperations;
using TStuff.Logic.Tests.Model;
using TStuff.Model.Queries;

namespace TStuff.Logic.Tests.Services.EntityOperations;

public class EntityQuerierServiceTests
{
    private Mock<IReadOnlyRepository<TestEntity>> _repositoryMock;
    private EntityQuerierService<TestEntity> _service;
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

        _service = new EntityQuerierService<TestEntity>(_repositoryMock.Object);
    }

    [Test]
    public async Task QueryAsync_WithDefaultParameters_ReturnsAllEntities()
    {
        // Act
        var result = await _service.QueryAsync();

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
    }

    [Test]
    public async Task QueryAsync_WithCustomPageSize_ReturnsPaginatedResults()
    {
        // Arrange
        var parameters = new RequestParameters { PageSize = 2, Page = 1 };

        // Act
        var result = await _service.QueryAsync(parameters);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.Data.Count, Is.EqualTo(2));
            Assert.That(result.Metadata.TotalItems, Is.EqualTo(3));
            Assert.That(result.Metadata.Page, Is.EqualTo(1));
            Assert.That(result.Metadata.PageSize, Is.EqualTo(2));
            Assert.That(result.Metadata.TotalPages, Is.EqualTo(2));
        });
    }

    [Test]
    public async Task QueryAsync_WithSearchTerm_ReturnsFilteredResults()
    {
        // Arrange
        var parameters = new RequestParameters { SearchTerm = "Test 1" };
        
        // Setup the repository to properly filter results
        _repositoryMock.Setup(r => r.GetAll())
            .Returns(_testData.Where(e => e.Name.Contains(parameters.SearchTerm)));

        // Act
        var result = await _service.QueryAsync(parameters);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.Data.Count, Is.EqualTo(1));
            Assert.That(result.Data.First().Name, Is.EqualTo("Test 1"));
            Assert.That(result.Metadata.TotalItems, Is.EqualTo(1));
            Assert.That(result.Metadata.TotalPages, Is.EqualTo(1));
        });
    }
}
