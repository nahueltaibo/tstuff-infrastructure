# TStuff Service Abstractions

This directory contains the core service interfaces that define the contract for entity operations in the TStuff application. The interfaces follow the Interface Segregation Principle (ISP) by splitting different responsibilities into focused interfaces.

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

## Getting Started

### Basic Setup in Program.cs

The simplest way to get started is to use the basic configuration:

```csharp
var builder = WebApplication.CreateBuilder(args);

// Add TStuff core services
builder.Services.AddTStuffLogic();

// Add your MongoDB connection
builder.Services.AddMongoDb(builder.Configuration);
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

// 2. Configure your database
builder.Services.AddMongoDb(builder.Configuration);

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

### Configuration in appsettings.json

```json
{
  "MongoDB": {
    "ConnectionString": "mongodb://localhost:27017",
    "DatabaseName": "TStuffDb"
  }
}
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

For detailed interface documentation, see the `Services/Abstractions` directory.