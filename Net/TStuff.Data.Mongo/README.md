# TStuff.Data.Mongo

MongoDB implementation of the TStuff.Data repository abstractions. This library provides concrete implementations of the repository interfaces for MongoDB.

## Setup

### Configuration

#### Program.cs Setup

Add MongoDB repositories to your application's service collection in Program.cs:

```csharp
using TStuff.Data.Mongo;

var builder = WebApplication.CreateBuilder(args);

// Get MongoDB settings from configuration
var mongoSettings = builder.Configuration.GetSection("MongoDB").Get<MongoSettings>();

// Add MongoDB repositories
builder.Services.AddMongoRepositories(options => {
    options.ConnectionString = mongoSettings.ConnectionString;
    options.DatabaseName = mongoSettings.DatabaseName;
});
```

#### appsettings.json Configuration

Add MongoDB connection settings to your appsettings.json:

```json
{
  "MongoDB": {
    "ConnectionString": "mongodb://localhost:27017",
    "DatabaseName": "YourDatabaseName"
  }
}
```

This will register:
- MongoDB-specific implementations of all entity operation interfaces
- The MongoDB client and database instances
- Base repository implementations from TStuff.Data

## Components

### Repository Implementations

#### MongoEntityFinder<E>
Implementation of `IEntityFinder<E>` that provides MongoDB-specific entity retrieval:
- Uses MongoDB's `FindAsync` operations for ID-based queries
- Handles MongoDB's BSON ID format automatically

#### MongoEntityInserter<E>
Implementation of `IEntityInserter<E>` that provides MongoDB-specific insertion operations:
- Uses MongoDB's `InsertOneAsync` and `InsertManyAsync` operations
- Handles document creation with proper ID generation

Additional implementations include:
- MongoEntityQuery<E>
- MongoEntityModifier<E>
- MongoEntityRemover<E>

### Usage Example

```csharp
// In your service/controller
public class UserService
{
    private readonly IRepository<User> repository;

    public UserService(IRepository<User> repository)
    {
        this.repository = repository;
    }

    public async Task<User?> GetUserAsync(string id)
    {
        return await repository.GetByIdAsync(id);
    }

    public async Task CreateUserAsync(User user)
    {
        await repository.AddAsync(user);
    }
}
```

## Entity Requirements

Entities must:
1. Inherit from `TStuff.Model.Data.Entity`
2. Use string IDs (MongoDB ObjectId will be handled internally)

Example entity:
```csharp
public class User : Entity
{
    public string Name { get; set; }
    public string Email { get; set; }
}
```

## Features

- Automatic MongoDB BSON mapping
- Built-in support for MongoDB transactions
- Proper handling of MongoDB ObjectId
- Async operations throughout
- Support for MongoDB's rich query capabilities through IQueryable
```

This README provides a comprehensive guide to using the MongoDB implementation, including setup instructions, available components, usage examples, and important requirements for entities. It helps developers understand how to properly integrate and use MongoDB with the TStuff infrastructure.