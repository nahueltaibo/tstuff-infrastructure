# Identity and Authorization

TStuff does not authenticate anyone. It assumes the host app has already established a user identity and exposes it through `IUserIdProvider`.

## `IUserIdProvider`

```csharp
public interface IUserIdProvider { string? GetUserId(); }
```

The consuming app implements this — typically reading a claim off `HttpContext.User` — and registers it. Every ownership rule below depends on it.

## Ownership model

`UserEntity` adds `OwnerId`. The `UserEntity*` services set `OwnerId` from `IUserIdProvider` on create when it is null, and delegate every access decision to an optional `IAuthorizer<UE>`.

The authorizer is an **optional constructor dependency**. If none is registered, `UserEntityService<UE>` behaves like a plain `Service<E>` with no ownership enforcement.

## Built-in authorizers

Both live in `TStuff.Application/Authorization` (namespace `TStuff.Application.Abstractions.Authorization`) and are **not** registered by `AddTStuffServices()` — register the one you want explicitly.

| Authorizer | Behavior |
| --- | --- |
| `OwnerAuthorizer<UE>` | Reads are filtered to `OwnerId == currentUserId`; any access to another owner's entity throws `NotAuthorizedException`. |
| `OwnerOrJobAuthorizer<UE>` | Same, except a caller whose user id equals the configured job user id bypasses all filters and checks. |

```csharp
builder.Services.AddScoped(typeof(IAuthorizer<>), typeof(OwnerAuthorizer<>));
```

`IAuthorizer<UE>` has two halves: `ApplyAuthorizationFilter` narrows an `IQueryable` for list queries, and the `EnsureUserCan*Async` methods guard single-entity and range operations.

## Background jobs

For work that runs without a signed-in user:

```json
{ "JobAuthentication": { "SystemUserId": "system|jobs" } }
```

`JobAuthenticationService` reads `JobAuthenticationOptions` and returns that id from `GetJobUserId()`. Pair it with `OwnerOrJobAuthorizer<UE>` and an `IUserIdProvider` that returns the same id in job context.

`IJobAuthenticationService.GetJobUserId()` is declared as returning `string?`; the implementation returns a non-nullable `string`.

## Auth0

`TStuff.Auth0` implements `IUserService` against the Auth0 Management API — it reads user profiles, it does not validate tokens. Add JWT bearer authentication yourself.

```json
{
  "Auth0": {
    "Domain": "your-tenant.region.auth0.com",
    "TenantDomain": "your-tenant.region.auth0.com",
    "Audience": "https://your-api-identifier",
    "ManagementApiAudience": "https://your-tenant.region.auth0.com/api/v2/",
    "ManagementApiClientId": "...",
    "ManagementApiClientSecret": "..."
  }
}
```

```csharp
builder.Services.Configure<Auth0Options>(builder.Configuration.GetSection("Auth0"));
builder.Services.AddScoped<IUserService, Auth0UserService>();
```

The management token is fetched once per service instance via `Lazy<Task<string>>`. `ManagementApiClient` calls use `TenantDomain`, not `Domain` — set both.

Requires an Auth0 Machine-to-Machine application with at least `read:users`.
