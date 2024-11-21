# TStuff.Data.Mongo

MongoDB implementation of the TStuff.Data repository abstractions. This library provides concrete implementations of the repository interfaces for MongoDB.

## Setup

### Required NuGet Packages

```xml
<ItemGroup>
    <PackageReference Include="Microsoft.Extensions.DependencyInjection.Abstractions" Version="7.0.0" />
    <PackageReference Include="MongoDB.Driver" Version="2.19.0" />
</ItemGroup>
```

### Configuration

There are two ways to configure MongoDB:

#### 1. Using Options Builder

```csharp
using TStuff.Data.Mongo;

var builder = WebApplication.CreateBuilder(args);

// Configure MongoDB with options builder
builder.Services.AddMongoRepositories(options => 
{
    options.ConnectionString = "mongodb://localhost:27017";
    options.DatabaseName = "YourDatabaseName";
});
```

#### 2. Using Configuration (appsettings.json)

```csharp
using TStuff.Data.Mongo;
using TStuff.Data.Mongo.Configuration;

var builder = WebApplication.CreateBuilder(args);

// Configure MongoDB from configuration
var mongoOptions = builder.Configuration.GetRequiredSection("MongoDB").Get<MongoOptions>();
// Add MongoDB repositories
builder.Services.AddMongoRepositories(mongoOptions);
```

With corresponding appsettings.json:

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
- MongoDB conventions for ID handling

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
    private readonly IEntityFinder<User> finder;
    private readonly IEntityInserter<User> inserter;

    public UserService(
        IEntityFinder<User> finder,
        IEntityInserter<User> inserter)
    {
        this.finder = finder;
        this.inserter = inserter;
    }

    public async Task<User?> GetUserAsync(string id)
    {
        return await finder.GetByIdAsync(id);
    }

    public async Task CreateUserAsync(User user)
    {
        await inserter.InsertAsync(user);
    }
}
```

## Entity Requirements

Entities must:
1. Inherit from `TStuff.Model.Data.Entity`
2. Use string IDs (MongoDB ObjectId will be handled internally)
3. Be decorated with `StoredInAttribute` to specify the collection name

Example entity:
```csharp
[StoredIn("users")]
public class User : Entity
{
    public string Name { get; set; }
    public string Email { get; set; }
}
```

## Features

- Automatic MongoDB BSON mapping with proper ID conventions
- Built-in support for MongoDB transactions
- Proper handling of MongoDB ObjectId through custom conventions
- Async operations throughout
- Support for MongoDB's rich query capabilities
- Automatic collection name resolution through attributes
```

The main changes in the README:
1. Added required NuGet packages section
2. Updated the configuration approach to match the current implementation
3. Added note about the required `StoredInAttribute`
4. Updated the service example to use individual operation interfaces
5. Removed comments from JSON examples
6. Added more details about the automatic configuration features