# TStuff Service Layer

This library provides a robust service layer for handling entity operations with built-in support for validation, authorization, and querying.

## Core Features

- CRUD operations with validation
- Authorization decorators
- Query handling with filtering, sorting, and pagination
- Extensible base services

## Getting Started

### Basic Setup

```csharp
var builder = WebApplication.CreateBuilder(args);

// Add core services
builder.Services.AddTStuffLogic();
```

### Adding Authorization

```csharp
// Add services with authorization
builder.Services.AddTStuffLogicWithAuthorization();

// Or configure separately
builder.Services
    .AddTStuffLogic()
    .AddTStuffAuthorization();
```

### Complete Setup Example

```csharp
var builder = WebApplication.CreateBuilder(args);

// 1. Add core services with authorization
builder.Services.AddTStuffLogicWithAuthorization();

// 2. Add custom validators
builder.Services.AddTStuffEntityValidator<User, UserValidator>();

// 3. Register your custom services
builder.Services.AddScoped<IUserService, UserService>();
```

## Creating Custom Services

### 1. Basic Read-Only Service

```csharp
// Define interface
public interface IProductReadOnlyService : IEntityReader<Product>
{
    Task<IEnumerable<Product>> GetActiveProductsAsync();
}

// Implement service
public class ProductReadOnlyService : EntityReaderService<Product>, IProductReadOnlyService
{
    private readonly IEntityQuery<Product> _query;
    private readonly IEntityFinder<Product> _finder;

    public ProductReadOnlyService(
        IEntityQuery<Product> query,
        IEntityFinder<Product> finder) 
        : base(query, finder)
    {
        _query = query;
        _finder = finder;
    }

    public async Task<IEnumerable<Product>> GetActiveProductsAsync()
    {
        return _query.GetAll().Where(p => p.IsActive);
    }
}
```

### 2. Full CRUD Service

```csharp
public interface IProductService : 
    IEntityReader<Product>,
    IEntityCreator<Product>,
    IEntityUpdater<Product>,
    IEntityDeleter<Product>
{
    Task<Product> DuplicateProductAsync(string productId);
}

public class ProductService : IProductService
{
    private readonly IEntityReader<Product> _reader;
    private readonly IEntityCreator<Product> _creator;
    private readonly IEntityUpdater<Product> _updater;
    private readonly IEntityDeleter<Product> _deleter;

    public ProductService(
        IEntityReader<Product> reader,
        IEntityCreator<Product> creator,
        IEntityUpdater<Product> updater,
        IEntityDeleter<Product> deleter)
    {
        _reader = reader;
        _creator = creator;
        _updater = updater;
        _deleter = deleter;
    }

    // Implement interface methods by delegating to injected services
    public IQueryable<Product> GetAll() => _reader.GetAll();
    public Task<Product?> GetByIdAsync(string id) => _reader.GetByIdAsync(id);
    public Task<Product> CreateAsync(Product entity) => _creator.CreateAsync(entity);
    public Task<Product> UpdateAsync(Product entity) => _updater.UpdateAsync(entity);
    public Task DeleteAsync(Product entity) => _deleter.DeleteAsync(entity);

    public async Task<Product> DuplicateProductAsync(string productId)
    {
        var original = await GetByIdAsync(productId);
        if (original == null) throw new NotFoundException(nameof(Product), productId);

        var duplicate = new Product
        {
            Name = $"{original.Name} (Copy)",
            // Copy other properties...
        };

        return await CreateAsync(duplicate);
    }
}
```

### 3. Custom Validation

```csharp
public class ProductValidator : EntityValidator<Product>
{
    public override async Task ValidateAsync(Product entity)
    {
        // First run base validation (handles DataAnnotations)
        await base.ValidateAsync(entity);

        var errors = new Dictionary<string, string>();

        if (entity.Price < 0)
        {
            errors.Add(nameof(entity.Price), "Price cannot be negative");
        }

        if (errors.Any())
        {
            throw new ValidationException(nameof(Product), errors);
        }
    }
}
```

### 4. Custom Authorization

```csharp
public class ProductAuthorizer : IEntityAuthorizer<Product>
{
    public Task EnsureCanCreateAsync(string userId, Product entity)
    {
        // Add your authorization logic
        return Task.CompletedTask;
    }

    public Task EnsureCanReadAsync(string userId, Product entity)
    {
        if (!entity.IsPublic && entity.OwnerId != userId)
        {
            throw new UnauthorizedAccessException("You cannot access this product");
        }
        return Task.CompletedTask;
    }

    public Task EnsureCanUpdateAsync(string userId, Product entity)
    {
        if (entity.OwnerId != userId)
        {
            throw new UnauthorizedAccessException("You cannot update this product");
        }
        return Task.CompletedTask;
    }

    public Task EnsureCanDeleteAsync(string userId, Product entity)
    {
        if (entity.OwnerId != userId)
        {
            throw new UnauthorizedAccessException("You cannot delete this product");
        }
        return Task.CompletedTask;
    }

    public IQueryable<Product> RestrictToUserAccess(string userId, IQueryable<Product> query)
    {
        return query.Where(p => p.IsPublic || p.OwnerId == userId);
    }
}
```

## Using Query Parameters

The EntityQuerierService supports advanced querying with filtering, sorting, and pagination:

```csharp
// Basic pagination
var response = await productService.GetAllAsync(new RequestParameters
{
    Page = 1,
    PageSize = 10
});

// Filtering (JSON format)
var filtered = await productService.GetAllAsync(new RequestParameters
{
    Filter = "[{\"property\":\"price\",\"value\":100}]"
});

// Sorting (JSON format)
var sorted = await productService.GetAllAsync(new RequestParameters
{
    Sort = "[{\"property\":\"price\",\"order\":\"desc\"}]"
});

// Combined parameters
var complex = await productService.GetAllAsync(new RequestParameters
{
    Page = 1,
    PageSize = 10,
    Filter = "[{\"property\":\"category\",\"value\":\"electronics\"}]",
    Sort = "[{\"property\":\"price\",\"order\":\"desc\"}]",
    SearchTerm = "laptop"
});
```

## Best Practices

1. **Service Registration**
   - Register interfaces, not concrete classes
   - Use scoped lifetime for services
   - Register validators early in the pipeline

2. **Authorization**
   - Always use authorization for sensitive data
   - Implement IEntityAuthorizer for fine-grained control
   - Use the built-in decorator pattern

3. **Validation**
   - Inherit from EntityValidator for custom validation
   - Use DataAnnotations for basic validation
   - Throw ValidationException for business rule violations

4. **Error Handling**
   - Use appropriate exception types
   - Let the framework handle common exceptions
   - Add custom exception handlers for business logic
