# TStuff.Infrastructure.Data.Postgres

PostgreSQL data access implementation for the TStuff framework using Entity Framework Core.

## Architecture Overview

The TStuff infrastructure follows a **Clean Architecture** pattern with clear separation between domain, application, and infrastructure layers:

```
┌─────────────────────────────────────────────────────────────┐
│                    Presentation Layer                       │
│                    (WebApi Controllers)                     │
└────────────────────┬────────────────────────────────────────┘
                     │
┌────────────────────▼────────────────────────────────────────┐
│                   Application Layer                         │
│              (UseCases, Abstractions)                       │
│  - IReadOnlyRepository / IRepository                        │
└────────────────────┬────────────────────────────────────────┘
                     │
┌────────────────────▼────────────────────────────────────────┐
│                  Infrastructure Layer                       │
│              (Data Access Implementations)                  │
│  - TStuff.Infrastructure.Data.Mongo                         │
│  - TStuff.Infrastructure.Data.Postgres (this library)       │
└────────────────────┬────────────────────────────────────────┘
                     │
┌────────────────────▼────────────────────────────────────────┐
│                     Domain Layer                            │
│              (Entities, Attributes)                         │
│  - Entity (base class with Id, CreatedOn, UpdatedOn)        │
│  - EncryptedAttribute, QuickSearchableAttribute             │
└─────────────────────────────────────────────────────────────┘
```

### Key Design Principles

1. **Repository Pattern**: All data access goes through repositories that implement `IReadOnlyRepository<E>` or `IRepository<E>`
2. **Dependency Injection**: All components are registered and resolved via DI container
3. **Abstraction over Implementation**: Application layer depends only on interfaces, not concrete implementations
4. **Encryption Support**: Built-in support for field-level encryption via `[Encrypted]` attribute
5. **Code-First Migrations**: Standard EF Core migrations for database schema management
6. **DbSet Registration**: Entities are registered via DbSet properties in your concrete DbContext

## Features

The Postgres implementation provides full repository functionality with:

- **Entity Framework Core 9.0** for ORM
- **UUID Primary Keys** using PostgreSQL's built-in `gen_random_uuid()` function
- **Standard EF Core naming conventions** (PascalCase by default)
- **Configurable query tracking** (enabled for writes, disabled for reads)
- **Code-first migrations** using EF Core's built-in migration system
- **Field-level encryption** for sensitive data
- **Abstract base DbContext** for consumer extension

### Core Capabilities

#### 1. DbContext Inheritance Pattern

Consumers create a concrete DbContext inheriting from `TStuffDbContext` and register entities via DbSet properties:

```csharp
public class MyAppDbContext : TStuffDbContext
{
    public MyAppDbContext(DbContextOptions<MyAppDbContext> options) 
        : base(options)
    {
    }
    
    // Register your entities as DbSet properties
    public DbSet<User> Users => Set<User>();
    public DbSet<Product> Products => Set<Product>();
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder); // IMPORTANT: Call base first
        
        // Add custom configuration here
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasIndex(u => u.Email).IsUnique();
            entity.Property(u => u.Email).HasMaxLength(255).IsRequired();
        });
    }
}
```

#### 2. Entity Definition

Define your entities by inheriting from `Entity`:

```csharp
public class User : Entity
{
    public string Email { get; set; }
    public string Name { get; set; }
    
    [Encrypted]
    public string Password { get; set; }
}
```

The base `Entity` class provides:
- `Id` (string) - Mapped to UUID in database with automatic generation
- `CreatedOn` (DateTime?) - Automatically set on insert
- `UpdatedOn` (DateTime?) - Automatically set on insert and update

#### 3. Automatic Timestamp Management

The DbContext automatically manages timestamps:
- `CreatedOn` and `UpdatedOn` are set on insert
- `UpdatedOn` is updated on every modification

#### 4. Field-Level Encryption

Properties marked with `[Encrypted]` are automatically encrypted before storage and decrypted after retrieval:

```csharp
public class Customer : Entity
{
    public string Name { get; set; }
    
    [Encrypted]
    public string SSN { get; set; }
    
    [Encrypted]
    public string CreditCardNumber { get; set; }
}
```

#### 5. LINQ Query Support

Repositories return `IQueryable<E>` allowing complex queries:

```csharp
var activeUsers = repository.GetAll()
    .Where(u => u.IsActive)
    .OrderBy(u => u.Name)
    .Skip(20)
    .Take(10)
    .ToList();
```

## Quick Start

### 1. Install Package

Add project reference to `TStuff.Infrastructure.Data.Postgres.csproj`

### 2. Create Your DbContext

```csharp
using Microsoft.EntityFrameworkCore;
using TStuff.Infrastructure.Data.Postgres.Configuration;

public class MyAppDbContext : TStuffDbContext
{
    public MyAppDbContext(DbContextOptions<MyAppDbContext> options) 
        : base(options)
    {
    }
    
    public DbSet<Product> Products => Set<Product>();
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        // Optional: Add custom configuration
        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasIndex(p => p.Name);
        });
    }
}
```

### 3. Create Design-Time Factory (for migrations)

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

public class MyAppDbContextFactory : IDesignTimeDbContextFactory<MyAppDbContext>
{
    public MyAppDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<MyAppDbContext>();
        optionsBuilder.UseNpgsql("Host=localhost;Port=5432;Database=myapp;Username=postgres;Password=postgres");
        
        return new MyAppDbContext(optionsBuilder.Options);
    }
}
```

### 4. Define Your Entities

```csharp
using TStuff.Domain.Entities;
using TStuff.Domain.Attributes;

public class Product : Entity
{
    public string Name { get; set; }
    public string Description { get; set; }
    public decimal Price { get; set; }
    
    [Encrypted]
    public string SupplierApiKey { get; set; }
}
```

### 5. Configure Services

```csharp
using TStuff.Infrastructure.Data.Postgres;

// In Program.cs
var connectionString = "Host=localhost;Port=5432;Database=myapp;Username=myuser;Password=mypass";

builder.Services.AddTStuffPostgresRepositories<MyAppDbContext>(connectionString);

// Register encryption service (required if any entities have [Encrypted] properties)
builder.Services.AddSingleton<IEncryptionService>(
    new AesEncryptionService("your-encryption-key-here"));
```

### 6. Create and Apply Migrations

```bash
# Create initial migration
dotnet ef migrations add InitialCreate

# Apply migrations
dotnet ef database update
```

### 7. Use Repository in Your Service

```csharp
using TStuff.Application.Abstractions.Data.Repositories;

public class ProductService
{
    private readonly IRepository<Product> _repository;
    
    public ProductService(IRepository<Product> repository)
    {
        _repository = repository;
    }
    
    public async Task<Product> CreateProductAsync(Product product)
    {
        await _repository.AddAsync(product);
        return product;
    }
    
    public async Task<IEnumerable<Product>> GetExpensiveProductsAsync()
    {
        var query = _repository.GetAll()
            .Where(p => p.Price > 1000)
            .OrderByDescending(p => p.Price);
            
        var results = query.ToList();
        
        // Post-process to decrypt encrypted fields
        _repository.PostProcessQueryResults(results);
        
        return results;
    }
}
```

### 8. Apply Migrations on Startup

```csharp
// In Program.cs
var app = builder.Build();

// Apply all pending migrations
await app.ApplyPostgresMigrationsAsync<MyAppDbContext>();

await app.RunAsync();
```

## Working with Migrations

### Creating Migrations

After defining entities or making schema changes:

```bash
# Create a migration
dotnet ef migrations add MigrationName

# List all migrations
dotnet ef migrations list

# Remove last migration (if not applied)
dotnet ef migrations remove
```

### Applying Migrations

#### Development

```bash
# Apply migrations manually
dotnet ef database update

# Or apply on application startup
await app.ApplyPostgresMigrationsAsync<MyAppDbContext>();
```

#### Production

Generate SQL scripts for your deployment pipeline:

```bash
# Generate SQL for all migrations
dotnet ef migrations script --idempotent --output deploy.sql

# Generate SQL for specific range
dotnet ef migrations script FromMigration ToMigration --output changes.sql
```

### Adding Indexes and Constraints

Use Fluent API in `OnModelCreating`:

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    base.OnModelCreating(modelBuilder);
    
    modelBuilder.Entity<User>(entity =>
    {
        entity.HasIndex(u => u.Email).IsUnique();
        entity.HasIndex(u => u.CreatedOn);
        entity.Property(u => u.Email).HasMaxLength(255).IsRequired();
    });
}
```

Then create a migration:

```bash
dotnet ef migrations add AddUserConstraints
```



## Custom Repositories

Extend base repositories for custom behavior:

```csharp
public class ProductRepository : PostgresRepository<Product>
{
    public ProductRepository(
        TStuffDbContext context, 
        IEncryptionService? encryptionService = null)
        : base(context, encryptionService)
    {
    }
    
    public async Task<IEnumerable<Product>> GetExpensiveProductsAsync()
    {
        var results = await dbSet
            .AsNoTracking()
            .Where(p => p.Price > 1000)
            .OrderByDescending(p => p.Price)
            .ToListAsync();
            
        foreach (var result in results)
        {
            ProcessEncryption(result, encrypt: false);
        }
        
        return results;
    }
}
```

Register custom repositories:

```csharp
builder.Services.AddScoped<ProductRepository>();
```

### Async materialization on custom repositories

`IReadOnlyRepository<E>` declares two members that let the service layer execute a composed query
asynchronously without knowing which provider is behind it:

```csharp
Task<int?>     TryCountAsync(IQueryable<E> query, CancellationToken ct = default);
Task<List<E>?> TryMaterializeAsync(IQueryable<E> query, CancellationToken ct = default);
```

Returning `null` means "not materialized asynchronously"; the caller then falls back to a synchronous
`Count()` / `ToList()`. Both members have a default implementation that does exactly that, so existing
repositories compile and behave correctly without change — but a repository that never overrides them
blocks a thread pool thread per round trip.

`ReadOnlyPostgresRepository<E>` and `PostgresRepository<E>` already override them. If you implement
`IReadOnlyRepository<E>` from scratch rather than deriving from those, override both and keep the type
guard, which must be evaluated **before** the async extension is called:

```csharp
using Microsoft.EntityFrameworkCore;         // ToListAsync / CountAsync
using Microsoft.EntityFrameworkCore.Query;   // IAsyncQueryProvider

public async Task<List<E>?> TryMaterializeAsync(IQueryable<E> query, CancellationToken ct = default)
{
    // A custom authorizer or service override can hand back a re-composed in-memory queryable that
    // EF Core cannot execute. Detect it by type and degrade, rather than catching the exception.
    if (query is not IAsyncEnumerable<E> || query.Provider is not IAsyncQueryProvider)
    {
        return null;
    }

    return await query.ToListAsync(ct);
}
```

Both halves of the guard are needed: `ToListAsync` requires an `IAsyncEnumerable<T>` source and
`CountAsync` requires an `IAsyncQueryProvider`.

## Integration Tests

The test project demonstrates how to write integration tests against a real Postgres database.

### Prerequisites

1. **Docker** installed and running
2. **PostgreSQL container** running on localhost:5432

### Starting the Test Database

Run a Postgres container:

```bash
docker run --name tstuff-postgres-test \
  -e POSTGRES_PASSWORD=postgres \
  -e POSTGRES_USER=postgres \
  -p 5432:5432 \
  -d postgres:16
```

Or using Docker Compose:

```yaml
# docker-compose.yml
version: '3.8'
services:
  postgres:
    image: postgres:16
    environment:
      POSTGRES_USER: postgres
      POSTGRES_PASSWORD: postgres
      POSTGRES_DB: postgres
    ports:
      - "5432:5432"
    volumes:
      - postgres_data:/var/lib/postgresql/data

volumes:
  postgres_data:
```

```bash
docker-compose up -d
```

### Running Tests

The tests will automatically:
1. Create the `tstuff_integration_tests` database if it doesn't exist
2. Enable required PostgreSQL extensions (`uuid-ossp`)
3. Create test tables with proper schema
4. Run all test cases
5. Clean up data between tests

Run tests using:

```bash
# Run all tests
dotnet test TStuff.Infrastructure.Data.Postgres.Tests

# Run specific test class
dotnet test --filter "FullyQualifiedName~PostgresRepositoryTests"

# Run with detailed output
dotnet test --verbosity detailed
```

### Test Structure

Tests inherit from `PostgresDbIntegrationTests` base class:

```csharp
[TestFixture]
public class MyRepositoryTests : PostgresDbIntegrationTests
{
    private TStuffDbContext _context;
    private IRepository<MyEntity> _repository;
    
    [SetUp]
    public void Setup()
    {
        _context = CreateDbContext();
        _repository = new PostgresRepository<MyEntity>(_context);
    }
    
    [TearDown]
    public void Teardown()
    {
        // Clean up
        _context.Set<MyEntity>().RemoveRange(_context.Set<MyEntity>());
        _context.SaveChanges();
        _context.Dispose();
    }
    
    [Test]
    public async Task MyTest()
    {
        // Arrange
        var entity = new MyEntity { Name = "Test" };
        
        // Act
        await _repository.AddAsync(entity);
        
        // Assert
        var result = await _repository.GetByIdAsync(entity.Id);
        Assert.That(result, Is.Not.Null);
    }
}
```

### Connection String Configuration

The default connection string is:
```
Host=localhost;Port=5432;Database=tstuff_integration_tests;Username=postgres;Password=postgres
```

To use a different configuration, modify `PostgresDbIntegrationTests.ConnectionString` constant.

### Continuous Integration

For CI environments, ensure the Postgres service is available:

**GitHub Actions example:**

```yaml
name: Run Tests

on: [push, pull_request]

jobs:
  test:
    runs-on: ubuntu-latest
    
    services:
      postgres:
        image: postgres:16
        env:
          POSTGRES_USER: postgres
          POSTGRES_PASSWORD: postgres
        ports:
          - 5432:5432
        options: >-
          --health-cmd pg_isready
          --health-interval 10s
          --health-timeout 5s
          --health-retries 5
    
    steps:
      - uses: actions/checkout@v3
      
      - name: Setup .NET
        uses: actions/setup-dotnet@v3
        with:
          dotnet-version: '10.0.x'
      
      - name: Run tests
        run: dotnet test TStuff.Infrastructure.Data.Postgres.Tests
```

## Best Practices

1. **Always call `base.OnModelCreating()`** first in your DbContext
2. **Use async methods** for all database operations
3. **Create indexes** via Fluent API for frequently queried fields
4. **Keep encryption keys secure** - use environment variables or key vaults
5. **Test against real database** - integration tests catch migration issues
6. **Generate SQL scripts for production** - review before applying
7. **Enable EF Core logging** during development for query optimization
8. **Use transactions** for multi-step operations that must be atomic

## Troubleshooting

### IEncryptionService Required

If you have `[Encrypted]` properties, register the encryption service:

```csharp
builder.Services.AddSingleton<IEncryptionService>(
    new AesEncryptionService("your-encryption-key"));
```

### Migration Not Found

Ensure you have a `IDesignTimeDbContextFactory` implementation in your project for EF Core CLI tools.

### Connection Pool Exhausted

Increase pool size in connection string:

```csharp
var connectionString = "Host=localhost;Port=5432;Database=myapp;Username=user;Password=pass;Maximum Pool Size=200";
```

### Database Does Not Exist

Apply migrations or ensure the database exists:

```bash
dotnet ef database update
```
