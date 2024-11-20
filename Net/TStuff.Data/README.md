# TStuff.Data

Data access abstractions for the TStuff infrastructure. This library provides repository interfaces and base implementations for data access operations.

## Components

### Repository Interfaces

#### IReadOnlyRepository<E>
Base interface for read-only operations that combines:
- IEntityQuery<E>: For querying all entities
- IEntityFinder<E>: For finding specific entities by ID(s)

The `ReadOnlyRepository<E>` class provides a default implementation of this interface, delegating operations to the underlying query and finder implementations.

#### IRepository<E>
Full CRUD repository interface that extends IReadOnlyRepository<E> and combines:
- IEntityInserter<E>: For creating entities
- IEntityModifier<E>: For updating entities
- IEntityRemover<E>: For deleting entities

The `Repository<E>` class provides a default implementation, inheriting from `ReadOnlyRepository<E>` and delegating operations to the respective implementations.

### Entity Operation Interfaces

The repository functionality is broken down into specialized interfaces for different data operations:

##### IEntityQuery<E>
Provides querying capabilities for entities:
- `GetAll()`: Returns an IQueryable of all entities of type E, allowing for further filtering and projection

##### IEntityFinder<E>
Handles entity retrieval by identifiers:
- `GetByIdAsync(string id)`: Retrieves a single entity by its ID
- `GetByIdsAsync(IEnumerable<string> ids)`: Retrieves multiple entities by their IDs

##### IEntityInserter<E>
Manages entity creation operations:
- `AddAsync(E entity)`: Inserts a single entity into the data store
- `AddRangeAsync(IEnumerable<E> entities)`: Inserts multiple entities in a batch operation

##### IEntityModifier<E>
Handles entity update operations:
- `UpdateAsync(E entity)`: Updates a single entity in the data store
- `UpdateRangeAsync(IEnumerable<E> entities)`: Updates multiple entities in a batch operation

##### IEntityRemover<E>
Manages entity deletion operations:
- `DeleteAsync(E entity)`: Removes a single entity from the data store
- `DeleteRangeAsync(IEnumerable<E> entities)`: Removes multiple entities in a batch operation

These interfaces follow the Interface Segregation Principle (ISP), allowing consumers to depend only on the specific operations they need. Each interface works with entities (E) that inherit from the base Entity class.

## Implementation Pattern

The repository implementations use a composition pattern where:

1. `ReadOnlyRepository<E>` takes IEntityQuery<E> and IEntityFinder<E> dependencies and implements IReadOnlyRepository<E>

2. `Repository<E>` inherits from ReadOnlyRepository<E> and takes additional dependencies:
   - IEntityInserter<E>
   - IEntityModifier<E>
   - IEntityRemover<E>

This pattern allows for:
- Flexible implementation of individual operations
- Easy unit testing through dependency injection
- Separation of concerns between different data operations
- The ability to create read-only repositories when write operations aren't needed

## Configuration

The library provides extension methods for easy setup in the dependency injection container:

### ConfigurationExtensions

The `ConfigurationExtensions` class provides the `AddRepositories()` extension method for `IServiceCollection` that registers the base repository implementations:

```csharp
services.AddRepositories();
```

This registers:
- `IReadOnlyRepository<E>` -> `ReadOnlyRepository<E>`
- `IRepository<E>` -> `Repository<E>`

Both are registered with scoped lifetime, meaning a new instance is created for each HTTP request in web applications.

Note: The individual entity operation interfaces (IEntityQuery<E>, IEntityFinder<E>, etc.) must be registered separately by the specific implementation libraries (e.g., TStuff.Data.Sql, TStuff.Data.Mongo).