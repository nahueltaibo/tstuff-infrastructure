# TStuff.Model

Core library containing domain models and shared types used across the TStuff infrastructure.

## Components

### Entities

- `Entity`: Base class for all domain entities
- `UserEntity`: Base class for entities that belong to a user

### Exceptions

- `BadRequestException`: Thrown when request validation fails
- `NotFoundException`: Thrown when a requested resource doesn't exist
- `NotAuthorizedException`: Thrown when user lacks required permissions

### Queries

- `RequestParameters`: Contains common query parameters (pagination, sorting, filtering)
- `QueryResponse<T>`: Wrapper for paginated query results
- `ResponseMetadata`: Contains pagination metadata

### Error Handling

- `ErrorResponse`: Standard error response model

## Usage

Reference this package when you need access to the core domain models and types: 