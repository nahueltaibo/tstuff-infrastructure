# TStuff.Auth0

Auth0 integration library for TStuff applications.

## Quick Start

### 1. Install NuGet Package

Install the TStuff.Auth0 package from NuGet:

```
Install-Package TStuff.Auth0
```

### 2. Configure Auth0 Settings

Add to your `appsettings.json`:

```json
{
  "Auth0": {
    "Domain": "your-tenant.region.auth0.com",
    "Audience": "https://your-api-identifier",
    "ClientId": "your-application-client-id",
    "ManagementApiClientId": "your-management-api-client-id",
    "ManagementApiClientSecret": "your-management-api-client-secret"
  }
}
```

### 3. Register Services

In your `Program.cs`:

```csharp
builder.Services.Configure<Auth0Options>(builder.Configuration.GetSection("Auth0"));
builder.Services.AddScoped<IUserService, Auth0UserService>();
```

## Basic Usage

```csharp
// Inject IUserService in your class
public class YourClass
{
    private readonly IUserService _userService;

    public YourClass(IUserService userService)
    {
        _userService = userService;
    }

    // Get user by Auth0 ID
    public async Task<User?> GetUser(string userId)
    {
        return await _userService.GetByXRefCodeAsync(userId);
    }

    // Get all users
    public async Task<QueryResponse<User>> GetUsers(int page = 1)
    {
        return await _userService.GetAllAsync(page);
    }
}
```

## Auth0 Setup Prerequisites

1. Auth0 account with a configured tenant
2. Regular Web Application in Auth0
3. Machine to Machine Application with `read:users` and `read:user_idp_tokens` permissions

For detailed documentation and advanced features, check out the [auth0.net Wiki](https://github.com/auth0/auth0.net).
