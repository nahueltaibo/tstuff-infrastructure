using Moq;
using TStuff.Data.Repositories.Abstractions;
using TStuff.Logic.EntityOperations;
using TStuff.Logic.Tests.Model;
using TStuff.Model.Queries;
using System.Text.Json;

namespace TStuff.Logic.Tests.EntityOperations;

public class EntityQuerierServiceTests
{
    private Mock<IEntityQuery<TestEntity>> _queryMock;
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

        _queryMock = new Mock<IEntityQuery<TestEntity>>();
        _queryMock.Setup(r => r.GetAll()).Returns(_testData);

        _service = new EntityQuerierService<TestEntity>(_queryMock.Object);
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

        _queryMock.Verify(r => r.GetAll(), Times.Once);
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
        var filteredData = _testData.Where(e => e.Name.Contains(parameters.SearchTerm)).AsQueryable();
        
        _queryMock.Setup(r => r.GetAll())
            .Returns(filteredData);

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

    [Test]
    public async Task QueryAsync_WithFilter_AppliesFiltering()
    {
        // Arrange
        var filter = new List<Filter>
        {
            new Filter 
            { 
                Property = "Name",
                Operation = "eq",
                Value = "Test 1"
            }
        };
        var filterJson = JsonSerializer.Serialize(filter, new JsonSerializerOptions 
        { 
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase 
        });
        var parameters = new RequestParameters { Filter = filterJson };

        // Setup filtered data
        var filteredData = _testData.Where(e => e.Name == "Test 1").AsQueryable();
        _queryMock.Setup(r => r.GetAll()).Returns(filteredData);

        // Act
        var result = await _service.QueryAsync(parameters);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.Data.Count, Is.EqualTo(1));
            Assert.That(result.Data.First().Name, Is.EqualTo("Test 1"));
            Assert.That(result.Metadata.TotalItems, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task QueryAsync_WithNotEqualFilter_AppliesFiltering()
    {
        // Arrange
        var filter = new List<Filter>
        {
            new Filter 
            { 
                Property = "Name",
                Operation = "ne",
                Value = "Test 1"
            }
        };
        var filterJson = JsonSerializer.Serialize(filter, new JsonSerializerOptions 
        { 
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase 
        });
        var parameters = new RequestParameters { Filter = filterJson };

        // Setup filtered data
        var filteredData = _testData.Where(e => e.Name != "Test 1").AsQueryable();
        _queryMock.Setup(r => r.GetAll()).Returns(filteredData);

        // Act
        var result = await _service.QueryAsync(parameters);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.Data.Count, Is.EqualTo(2));
            Assert.That(result.Data.All(e => e.Name != "Test 1"), Is.True);
            Assert.That(result.Metadata.TotalItems, Is.EqualTo(2));
        });
    }

    [Test]
    public async Task QueryAsync_WithContainsFilter_AppliesFiltering()
    {
        // Arrange
        var filter = new List<Filter>
        {
            new Filter 
            { 
                Property = "Name",
                Operation = "contains",
                Value = "Test"
            }
        };
        var filterJson = JsonSerializer.Serialize(filter, new JsonSerializerOptions 
        { 
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase 
        });
        var parameters = new RequestParameters { Filter = filterJson };

        // Setup filtered data
        var filteredData = _testData.Where(e => e.Name.Contains("Test")).AsQueryable();
        _queryMock.Setup(r => r.GetAll()).Returns(filteredData);

        // Act
        var result = await _service.QueryAsync(parameters);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.Data.Count, Is.EqualTo(3));
            Assert.That(result.Data.All(e => e.Name.Contains("Test")), Is.True);
            Assert.That(result.Metadata.TotalItems, Is.EqualTo(3));
        });
    }

    [Test]
    public async Task QueryAsync_WithInFilter_AppliesFiltering()
    {
        // Arrange
        var filter = new List<Filter>
        {
            new Filter 
            { 
                Property = "Name",
                Operation = "in",
                Value = new[] { "Test 1", "Test 2" }
            }
        };
        var filterJson = JsonSerializer.Serialize(filter, new JsonSerializerOptions 
        { 
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase 
        });
        var parameters = new RequestParameters { Filter = filterJson };

        // Setup filtered data
        var filteredData = _testData.Where(e => new[] { "Test 1", "Test 2" }.Contains(e.Name)).AsQueryable();
        _queryMock.Setup(r => r.GetAll()).Returns(filteredData);

        // Act
        var result = await _service.QueryAsync(parameters);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.Data.Count, Is.EqualTo(2));
            Assert.That(result.Data.All(e => new[] { "Test 1", "Test 2" }.Contains(e.Name)), Is.True);
            Assert.That(result.Metadata.TotalItems, Is.EqualTo(2));
        });
    }

    [Test]
    public async Task QueryAsync_WithMultipleFilters_AppliesAllFilters()
    {
        // Arrange
        var filters = new List<Filter>
        {
            new Filter 
            { 
                Property = "Name",
                Operation = "contains",
                Value = "Test"
            },
            new Filter 
            { 
                Property = "Id",
                Operation = "eq",
                Value = "1"
            }
        };
        var filterJson = JsonSerializer.Serialize(filters, new JsonSerializerOptions 
        { 
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase 
        });
        var parameters = new RequestParameters { Filter = filterJson };

        // Setup filtered data
        var filteredData = _testData.Where(e => e.Name.Contains("Test") && e.Id == "1").AsQueryable();
        _queryMock.Setup(r => r.GetAll()).Returns(_testData);

        // Act
        var result = await _service.QueryAsync(parameters);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.Data.Count, Is.EqualTo(1));
            Assert.That(result.Data.First().Name, Is.EqualTo("Test 1"));
            Assert.That(result.Data.First().Id, Is.EqualTo("1"));
            Assert.That(result.Metadata.TotalItems, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task QueryAsync_WithFilterAndSort_AppliesBoth()
    {
        // Arrange
        var filter = new List<Filter>
        {
            new Filter 
            { 
                Property = "Name",
                Operation = "contains",
                Value = "Test"
            }
        };
        var sort = new List<Sort>
        {
            new Sort 
            { 
                Property = "Name",
                Order = "desc"
            }
        };
        
        var filterJson = JsonSerializer.Serialize(filter, new JsonSerializerOptions 
        { 
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase 
        });
        var sortJson = JsonSerializer.Serialize(sort, new JsonSerializerOptions 
        { 
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase 
        });
        
        var parameters = new RequestParameters 
        { 
            Filter = filterJson,
            Sort = sortJson
        };

        // Setup filtered and sorted data
        var processedData = _testData
            .Where(e => e.Name.Contains("Test"))
            .OrderByDescending(e => e.Name)
            .AsQueryable();
        _queryMock.Setup(r => r.GetAll()).Returns(_testData);

        // Act
        var result = await _service.QueryAsync(parameters);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.Data.Count, Is.EqualTo(3));
            Assert.That(result.Data.First().Name, Is.EqualTo("Test 3"));
            Assert.That(result.Data.Last().Name, Is.EqualTo("Test 1"));
            Assert.That(result.Metadata.TotalItems, Is.EqualTo(3));
        });
    }

    [Test]
    public async Task QueryAsync_WithInvalidOperation_ReturnsUnfilteredData()
    {
        // Arrange
        var filter = new List<Filter>
        {
            new Filter 
            { 
                Property = "Name",
                Operation = "invalidOperation",
                Value = "Test 1"
            }
        };
        var filterJson = JsonSerializer.Serialize(filter, new JsonSerializerOptions 
        { 
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase 
        });
        var parameters = new RequestParameters { Filter = filterJson };

        // Setup to return original unfiltered data
        var unfilteredData = new List<TestEntity>
        {
            new() { Id = "1", Name = "Test 1" },
            new() { Id = "2", Name = "Test 2" },
            new() { Id = "3", Name = "Test 3" }
        }.AsQueryable();
        
        _queryMock.Setup(r => r.GetAll()).Returns(unfilteredData);

        // Act
        var result = await _service.QueryAsync(parameters);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.Data.Count, Is.EqualTo(3));
            Assert.That(result.Metadata.TotalItems, Is.EqualTo(3));
            Assert.That(result.Data.Select(e => e.Id), Is.EquivalentTo(unfilteredData.Select(e => e.Id)));
            Assert.That(result.Data.Select(e => e.Name), Is.EquivalentTo(unfilteredData.Select(e => e.Name)));
        });
        _queryMock.Verify(r => r.GetAll(), Times.Once);
    }

    [Test]
    public async Task QueryAsync_WithInvalidFilterProperty_ReturnsUnfilteredData()
    {
        // Arrange
        var filter = new List<Filter>
        {
            new Filter 
            { 
                Property = "InvalidProperty",
                Operation = "eq",
                Value = "Test 1"
            }
        };
        var filterJson = JsonSerializer.Serialize(filter, new JsonSerializerOptions 
        { 
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase 
        });
        var parameters = new RequestParameters { Filter = filterJson };

        // Setup to return original unfiltered data
        var unfilteredData = new List<TestEntity>
        {
            new() { Id = "1", Name = "Test 1" },
            new() { Id = "2", Name = "Test 2" },
            new() { Id = "3", Name = "Test 3" }
        }.AsQueryable();
        
        _queryMock.Setup(r => r.GetAll()).Returns(unfilteredData);

        // Act
        var result = await _service.QueryAsync(parameters);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.Data.Count, Is.EqualTo(3));
            Assert.That(result.Metadata.TotalItems, Is.EqualTo(3));
            Assert.That(result.Data.Select(e => e.Id), Is.EquivalentTo(unfilteredData.Select(e => e.Id)));
            Assert.That(result.Data.Select(e => e.Name), Is.EquivalentTo(unfilteredData.Select(e => e.Name)));
        });
        _queryMock.Verify(r => r.GetAll(), Times.Once);
    }

    [Test]
    public async Task QueryAsync_WithSort_AppliesSorting()
    {
        // Arrange
        var sort = new List<Sort>
        {
            new Sort { Property = nameof(TestEntity.Name), Order = "desc" }
        };
        var sortJson = JsonSerializer.Serialize(sort, new JsonSerializerOptions 
        { 
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase 
        });
        var parameters = new RequestParameters { Sort = sortJson };

        var expectedData = _testData.OrderByDescending(e => e.Name);
        _queryMock.Setup(r => r.GetAll()).Returns(_testData);  // Return unordered data

        // Act
        var result = await _service.QueryAsync(parameters);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.Data.Count, Is.EqualTo(3));
            Assert.That(result.Data.First().Name, Is.EqualTo("Test 3"));
            Assert.That(result.Data.Last().Name, Is.EqualTo("Test 1"));
        });
        _queryMock.Verify(r => r.GetAll(), Times.Once);
    }

    [Test]
    public async Task QueryAsync_WithInvalidFilter_IgnoresFilter()
    {
        // Arrange
        var parameters = new RequestParameters { Filter = "invalid json" };

        // Act
        var result = await _service.QueryAsync(parameters);

        // Assert
        Assert.That(result.Data.Count, Is.EqualTo(_testData.Count()));
        _queryMock.Verify(r => r.GetAll(), Times.Once);
    }

    [Test]
    public async Task QueryAsync_WithInvalidSort_IgnoresSort()
    {
        // Arrange
        var parameters = new RequestParameters { Sort = "invalid json" };

        // Act
        var result = await _service.QueryAsync(parameters);

        // Assert
        Assert.That(result.Data.Count, Is.EqualTo(_testData.Count()));
        _queryMock.Verify(r => r.GetAll(), Times.Once);
    }
}
