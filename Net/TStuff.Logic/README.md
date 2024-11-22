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

You can add authorization in two ways:

1. **For specific entities only** (recommended):
```csharp
// Add authorization only for User and Document entities
builder.Services.AddTStuffLogic()
    .AddTStuffAuthorization(
        typeof(User),
        typeof(Document)
    );
```

2. **For all entities** (not recommended):
```csharp
// This will add authorization decorators to all entity types
builder.Services.AddTStuffLogicWithAuthorization();
```

### Custom Authorization

1. Create your custom authorizer by implementing `IEntityAuthorizer<T>`:

```csharp
public class ProductAuthorizer : IEntityAuthorizer<Product>
{
    private readonly IUserIdProvider _userIdProvider;

    public ProductAuthorizer(IUserIdProvider userIdProvider)
    {
        _userIdProvider = userIdProvider;
    }

    public async Task EnsureCanCreateAsync(string userId, Product entity)
    {
        // Example: Only allow creation if the user is set as the owner
        if (entity.OwnerId != userId)
        {
            throw new UnauthorizedAccessException("You can only create products for yourself");
        }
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

    public QueryParameters RestrictToUserAccess(string userId, QueryParameters parameters)
    {
        // Add filter to only show public products or products owned by the user
        parameters.Filters = parameters.Filters ?? new List<FilterParameter>();
        parameters.Filters.Add(new FilterParameter 
        { 
            Logic = "or",
            Filters = new[]
            {
                new FilterParameter 
                { 
                    Property = "IsPublic",
                    Operator = "eq",
                    Value = true
                },
                new FilterParameter 
                { 
                    Property = "OwnerId",
                    Operator = "eq",
                    Value = userId
                }
            }
        });
        
        return parameters;
    }
}
```

2. Register your custom authorizer and enable authorization for the entity:

```csharp
// Register your custom authorizer
builder.Services.AddScoped<IEntityAuthorizer<Product>, ProductAuthorizer>();

// Enable authorization for the Product entity
builder.Services.AddTStuffAuthorization(typeof(Product));

// Don't forget to register your IUserIdProvider implementation
builder.Services.AddScoped<IUserIdProvider, YourUserIdProvider>();
```

3. Implement your `IUserIdProvider`:

```csharp
public class YourUserIdProvider : IUserIdProvider
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public YourUserIdProvider(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Task<string> GetCurrentUserIdAsync()
    {
        // Get the user ID from your authentication system
        var userId = _httpContextAccessor.HttpContext?.User?.FindFirst("sub")?.Value;
        if (string.IsNullOrEmpty(userId))
        {
            throw new UnauthorizedAccessException("User is not authenticated");
        }
        return Task.FromResult(userId);
    }
}
```

3. If you don't register a custom authorizer, the `DefaultEntityAuthorizer` will be used, which allows all operations.

### Best Practices for Authorization

1. **Be Selective**
   - Only add authorization to entities that need it
   - Use `AddTStuffAuthorization(types...)` instead of `AddTStuffLogicWithAuthorization()`
   - The default authorizer allows everything, so it's safe for public entities

2. **Query Restrictions**
   - Use `RestrictToUserAccess` to add filters at the query level
   - This ensures efficient database queries by filtering early
   - Combine with existing filters using appropriate logic operators

3. **Authorization Granularity**
   - Implement specific checks for Create/Read/Update/Delete operations
   - Consider user roles and permissions in your authorizer
   - Use dependency injection to access user services and other dependencies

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

## Using Query Parameters

The EntityQuerierService supports advanced querying with filtering, sorting, and pagination:

```csharp
// Basic pagination
var response = await productService.GetAllAsync(new QueryParameters
{
    Page = 1,
    PageSize = 10
});

// Filtering (JSON format)
var filtered = await productService.GetAllAsync(new QueryParameters
{
    Filter = "[{\"property\":\"price\",\"value\":100}]"
});

// Sorting (JSON format)
var sorted = await productService.GetAllAsync(new QueryParameters
{
    Sort = "[{\"property\":\"price\",\"order\":\"desc\"}]"
});

// Combined parameters
var complex = await productService.GetAllAsync(new QueryParameters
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
