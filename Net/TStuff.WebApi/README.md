# TStuff.WebApi

This project contains the web API layer of the TStuff application, handling HTTP requests, middleware, and API endpoints.

## Key Components

### Controllers

#### ReadOnlyController<E>
Base controller providing read operations for entities. Implements endpoints for retrieving data:
- `GET /{controller}/{id}` - Get entity by ID
- `GET /{controller}` - Get all entities with optional filtering and pagination

Example usage:
```csharp
[ApiController]
[Route("api/[controller]")]
public class BooksController : ReadOnlyController<Book>
{
    public BooksController(IEntityReader<Book> reader) 
        : base(reader)
    {
    }
}
```

#### CrudController<E>
Extends ReadOnlyController to provide full CRUD operations:
- Inherits all read operations from ReadOnlyController
- `POST /{controller}` - Create new entity
- `PUT /{controller}/{id}` - Update existing entity
- `DELETE /{controller}/{id}` - Delete entity

Example usage:
```csharp
[ApiController]
[Route("api/[controller]")]
public class ProductsController : CrudController<Product>
{
    public ProductsController(
        IEntityReader<Product> reader,
        IEntityCreator<Product> creator,
        IEntityUpdater<Product> updater,
        IEntityDeleter<Product> deleter) 
        : base(reader, creator, updater, deleter)
    {
    }
}
```

### Middleware

- `ExceptionHandlingMiddleware`: Global exception handler that converts different types of exceptions into appropriate HTTP responses:
  - `ValidationException` → 400 Bad Request
  - `NotFoundException` → 404 Not Found
  - `NotAuthorizedException` → 403 Forbidden
  - `BadRequestException` → 400 Bad Request
  - Other exceptions → 500 Internal Server Error

### Problem Details

- `CustomProblemDetailsFactory`: Customizes the format of problem details returned by the API when errors occur, following the RFC 7807 specification.

### Configuration

- `ConfigurationExtensions`: Contains extension methods for configuring the web API services and middleware pipeline.

## Error Handling

The API uses a standardized error response format through the `ErrorResponse` class, which includes:
- A message describing the error
- Optional collection of validation errors
- Appropriate HTTP status codes

## Setup

### Service Configuration

Add these services to your `Program.cs`:

```csharp
// Register TStuff WebApi services
builder.Services.AddWebApiServices();

// If using MongoDB
builder.Services.AddMongoDb(builder.Configuration);
```

### Middleware Configuration

Add these middleware components to your pipeline:

```csharp
// Add TStuff middleware
app.UseExceptionHandling();
```

### Required Configuration Settings

Add these settings to your appsettings.json:

```json
{
  "MongoDB": {
    "ConnectionString": "your_mongodb_connection_string",
    "DatabaseName": "your_database_name"
  }
}
```

## Query Parameters

When using the GET endpoints, you can include the following query parameters:
- `pageSize`: Number of items per page
- `pageNumber`: Page number (1-based)
- `orderBy`: Property name to sort by
- `orderDirection`: "asc" or "desc"
- `filter`: Search term for filtering results

Example:
```
GET /api/products?pageSize=10&pageNumber=1&orderBy=name&orderDirection=asc&filter=book
```

## Dependencies

- TStuff.Model: Contains domain models and exceptions
- TStuff.Logic: Contains business logic and services
- Microsoft.AspNetCore.Mvc: For API controller functionality