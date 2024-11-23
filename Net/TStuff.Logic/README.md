# TStuff Service Abstractions

This directory contains the core service interfaces that define the contract for entity operations in the TStuff application. The interfaces follow the Interface Segregation Principle (ISP) by splitting different responsibilities into focused interfaces.

## Getting Started

### Basic Setup in Program.cs

The simplest way to get started is to use the basic configuration:

```csharp
var builder = WebApplication.CreateBuilder(args);

// Add TStuff core services
builder.Services.AddTStuffLogic();

```

### Adding Authorization

To include authorization checks for all entity operations:

```csharp
builder.Services
    .AddTStuffLogic()
    .AddTStuffAuthorization();

// Or use the combined method
builder.Services.AddTStuffLogicWithAuthorization();
```

### Complete Setup Example

```csharp
var builder = WebApplication.CreateBuilder(args);

// 1. Add TStuff core services with authorization
builder.Services.AddTStuffLogicWithAuthorization();

// 2. Configure your database (Check TStuff.Mongo README for more details)
builder.Services.AddMongoRepositories(options =>
{
    options.ConnectionString = "mongodb://localhost:27017";
    options.DatabaseName = "YourDatabaseName";
});

// 3. Add custom validators for specific entities
builder.Services
    .AddTStuffEntityValidator<User, UserValidator>()
    .AddTStuffEntityValidator<Product, ProductValidator>();

// 4. Add custom query strategies
builder.Services
    .AddTStuffQueryStrategy<User, UserQueryStrategy>()
    .AddTStuffQueryStrategy<Product, ProductSearchStrategy>();

// 5. Register your services
builder.Services.AddScoped<IUserService, UserService>();
```


## Common Scenarios

### Adding a Custom Service

1. Create your service interface:

```csharp
public interface IProductService : IService<Product>
{
    Task<IEnumerable<Product>> GetFeaturedProducts();
}
```

2. Register in Program.cs:

```csharp
builder.Services.AddScoped<IProductService, ProductService>();
```

### Adding Custom Authorization

1. Register your authorizer:

```csharp
builder.Services.AddScoped<IEntityAuthorizer<Product>, ProductAuthorizer>();
```

### Using Query Parameters

```csharp
// In your controller or service
var parameters = new RequestParameters
{
    Page = 1,
    PageSize = 10,
    Sort = "name:asc",
    Filter = "category:electronics,inStock:true"
};

var result = await _productService.GetAllAsync(parameters);
```

## Best Practices

1. **Service Registration**:

   - Register interfaces, not concrete classes
   - Use scoped lifetime for services
   - Register validators and query strategies early

2. **Authorization**:

   - Always add authorization when dealing with sensitive data
   - Use the built-in decorator pattern for consistent auth checks

3. **Configuration**:

   - Keep database configuration in appsettings.json
   - Use strongly-typed configuration when possible

4. **Error Handling**:
   - Let the framework handle common exceptions
   - Add custom exception handlers for business logic


## Core Interfaces

### Base Entity Operations

- `IEntityReader<E>`: Defines methods for reading entities

  - `GetAll()`: Returns all entities as IQueryable
  - `GetByIdAsync(string id)`: Retrieves a single entity by ID
  - `GetAllAsync(RequestParameters?)`: Gets paginated results with optional query parameters

- `IEntityCreator<E>`: Handles entity creation operations

  - `AddAsync(E entity)`: Adds a single entity
  - `AddRangeAsync(IEnumerable<E>)`: Adds multiple entities

- `IEntityUpdater<E>`: Manages entity updates

  - `UpdateAsync(E entity)`: Updates a single entity
  - `UpdateRangeAsync(IEnumerable<E>)`: Updates multiple entities

- `IEntityDeleter<E>`: Handles entity deletion
  - `DeleteAsync(E entity)`: Deletes a single entity
  - `DeleteRangeAsync(IEnumerable<E>)`: Deletes multiple entities

### Supporting Interfaces

- `IEntityAuthorizer<E>`: Handles authorization checks for entity operations

  - Ensures users have appropriate permissions for CRUD operations
  - Provides query filtering based on user access

- `IEntityValidator<E>`: Validates entities before operations

  - `ValidateAsync(E entity)`: Validates a single entity
  - `ValidateRangeAsync(IEnumerable<E>)`: Validates multiple entities

- `IQueryStrategy<E>`: Defines how to apply query parameters

  - Handles filtering, sorting, and other query modifications

- `IUserIdProvider`: Provides the current user's ID
  - Used for authorization and auditing

### Composite Interfaces

- `IReadOnlyService<E>`: Combines read-only operations

  - Inherits from `IEntityReader<E>`

- `IService<E>`: Full-featured service interface
  - Combines `IReadOnlyService<E>`, `IEntityCreator<E>`, `IEntityUpdater<E>`, and `IEntityDeleter<E>`

### Specialized Services

- `IUserService`: Specific interface for user-related operations
  - Handles user lookups and queries

## Type Constraints

All generic interfaces where `E` is used require that `E` inherits from the `Entity` base class, ensuring that all entities have the basic properties and behavior defined in the base class.

## Advanced Examples

### Creating User-Specific Account Service

Here's an example of implementing a read-only account service that ensures users can only access their own accounts.

1. First, define the Account entity:

```csharp
public class Account : Entity
{
    public string UserId { get; set; } = string.Empty;
    public string AccountNumber { get; set; } = string.Empty;
    public decimal Balance { get; set; }
    // ... other properties
}
```

2. Create the service interface:

```csharp
public interface IAccountReadOnlyService : IReadOnlyService<Account>
{
    Task<IEnumerable<Account>> GetUserAccountsAsync();
    Task<Account?> GetUserAccountByNumberAsync(string accountNumber);
}
```

3. Implement the account-specific query strategy:

```csharp
public class AccountQueryStrategy : DefaultQueryStrategy<Account>
{
    private readonly IUserIdProvider userIdProvider;

    public AccountQueryStrategy(IUserIdProvider userIdProvider)
    {
        this.userIdProvider = userIdProvider;
    }

    public override IQueryable<Account> ApplyQuery(IQueryable<Account> query, RequestParameters parameters)
    {
        // Always filter by current user first
        var userId = userIdProvider.GetCurrentUserIdAsync().GetAwaiter().GetResult();
        query = query.Where(a => a.UserId == userId);

        // Apply base query strategy (search, filter, sort)
        return base.ApplyQuery(query, parameters);
    }

    protected override IQueryable<Account> ApplySearchTerm(IQueryable<Account> query, string searchTerm)
    {
        return query.Where(a => a.AccountNumber.Contains(searchTerm));
    }

    protected override IQueryable<Account> ApplySorting(IQueryable<Account> query, IEnumerable<Sort> sorts)
    {
        var firstSort = sorts.FirstOrDefault();
        if (firstSort == null) return query.OrderBy(a => a.AccountNumber);

        return (firstSort.Property?.ToLower(), firstSort.Order?.ToLower()) switch
        {
            ("balance", "desc") => query.OrderByDescending(a => a.Balance),
            ("balance", _) => query.OrderBy(a => a.Balance),
            ("number", "desc") => query.OrderByDescending(a => a.AccountNumber),
            ("number", _) => query.OrderBy(a => a.AccountNumber),
            _ => query.OrderBy(a => a.AccountNumber)
        };
    }

    protected override IQueryable<Account> ApplyFiltering(IQueryable<Account> query, IList<Filter> filters)
    {
        foreach (var filter in filters)
        {
            query = filter.Property?.ToLower() switch
            {
                "minbalance" => query.Where(a => a.Balance >= Convert.ToDecimal(filter.Value)),
                "maxbalance" => query.Where(a => a.Balance <= Convert.ToDecimal(filter.Value)),
                "number" => query.Where(a => a.AccountNumber == filter.Value?.ToString()),
                _ => query
            };
        }
        return query;
    }
}
```

4. Implement the account authorizer:

```csharp
public class AccountAuthorizer : IEntityAuthorizer<Account>
{
    public Task EnsureCanReadAsync(string userId, Account entity)
    {
        if (entity.UserId != userId)
        {
            throw new UnauthorizedAccessException("You can only access your own accounts");
        }
        return Task.CompletedTask;
    }

    public IQueryable<Account> RestrictToUserAccess(string userId, IQueryable<Account> query)
    {
        return query.Where(a => a.UserId == userId);
    }

    // Implement other IEntityAuthorizer methods...
}
```

5. Implement the service:

```csharp
public class AccountReadOnlyService : EntityReaderService<Account>, IAccountReadOnlyService
{
    private readonly IUserIdProvider userIdProvider;
    private readonly IReadOnlyRepository<Account> repository;

    public AccountReadOnlyService(
        IReadOnlyRepository<Account> repository,
        IQueryStrategy<Account> queryStrategy,
        IUserIdProvider userIdProvider) 
        : base(repository, queryStrategy)
    {
        this.userIdProvider = userIdProvider;
        this.repository = repository;
    }

    public async Task<IEnumerable<Account>> GetUserAccountsAsync()
    {
        var userId = await userIdProvider.GetCurrentUserIdAsync();
        return repository.GetAll().Where(a => a.UserId == userId);
    }

    public async Task<Account?> GetUserAccountByNumberAsync(string accountNumber)
    {
        var userId = await userIdProvider.GetCurrentUserIdAsync();
        return await repository.GetAll()
            .Where(a => a.UserId == userId && a.AccountNumber == accountNumber)
            .FirstOrDefaultAsync();
    }
}
```

6. Register the services in Program.cs:

```csharp
builder.Services
    .AddTStuffLogicWithAuthorization()
    .AddScoped<IAccountReadOnlyService, AccountReadOnlyService>()
    .AddScoped<IEntityAuthorizer<Account>, AccountAuthorizer>()
    .AddScoped<IQueryStrategy<Account>, AccountQueryStrategy>();
```

This example demonstrates:
- User-specific data access using the new DefaultQueryStrategy as a base
- Custom query strategy with specific search, filter, and sort implementations
- Authorization checks
- Extended service functionality
- Integration with the base TStuff.Logic infrastructure

Example usage:
```csharp
// Get all accounts with balance > 1000, sorted by balance descending
var parameters = new RequestParameters
{
    Filter = "[{\"property\":\"minbalance\",\"value\":1000}]",
    Sort = "[{\"property\":\"balance\",\"order\":\"desc\"}]"
};

var response = await accountService.GetAllAsync(parameters);
```

### Using Default Query Strategy

Here's a simpler example using the DefaultQueryStrategy with a Product entity:

1. Define the Product entity:

```csharp
public class Product : Entity
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string Category { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}
```

2. Create the service interface:

```csharp
public interface IProductReadOnlyService : IReadOnlyService<Product>
{
    Task<IEnumerable<Product>> GetActiveProductsAsync();
}
```

3. Implement the service using the default query strategy:

```csharp
public class ProductReadOnlyService : EntityReaderService<Product>, IProductReadOnlyService
{
    private readonly IReadOnlyRepository<Product> repository;

    public ProductReadOnlyService(
        IReadOnlyRepository<Product> repository,
        IQueryStrategy<Product> queryStrategy) 
        : base(repository, queryStrategy)
    {
        this.repository = repository;
    }

    public async Task<IEnumerable<Product>> GetActiveProductsAsync()
    {
        return await repository.GetAll()
            .Where(p => p.IsActive)
            .ToListAsync();
    }
}
```

4. Register the services in Program.cs:

```csharp
builder.Services
    .AddTStuffLogic()
    .AddScoped<IProductReadOnlyService, ProductReadOnlyService>()
    .AddScoped<IQueryStrategy<Product>, DefaultQueryStrategy<Product>>();
```

Example usage with the default query strategy:

```csharp
// Get all products
var allProducts = await productService.GetAllAsync();

// Get products with pagination
var pagedProducts = await productService.GetAllAsync(new RequestParameters 
{
    Page = 1,
    PageSize = 10
});

// Search products (will need to be handled in a derived query strategy)
var searchResults = await productService.GetAllAsync(new RequestParameters 
{
    SearchTerm = "laptop"
});

// Filter products using JSON filter string
var filterParams = new RequestParameters 
{
    Filter = "[{\"property\":\"category\",\"value\":\"electronics\"},{\"property\":\"price\",\"value\":1000}]"
};
var filteredProducts = await productService.GetAllAsync(filterParams);

// Sort products using JSON sort string
var sortParams = new RequestParameters 
{
    Sort = "[{\"property\":\"price\",\"order\":\"desc\"}]"
};
var sortedProducts = await productService.GetAllAsync(sortParams);

// Combine multiple parameters
var complexParams = new RequestParameters 
{
    Page = 1,
    PageSize = 10,
    Filter = "[{\"property\":\"category\",\"value\":\"electronics\"}]",
    Sort = "[{\"property\":\"price\",\"order\":\"desc\"}]",
    SearchTerm = "laptop"
};
var complexResult = await productService.GetAllAsync(complexParams);
```

Note: To implement specific search, filter, or sort behavior, you would need to create a custom query strategy that inherits from DefaultQueryStrategy<Product>. The default implementation will return the query unchanged for these operations.
