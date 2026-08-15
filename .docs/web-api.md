# Web API

`TStuff.Presentation.WebApi` ships generic ASP.NET Core controller base classes. Consuming apps subclass them with a concrete entity type; routing uses `[Route("[controller]")]`, so the subclass name determines the path.

## Controller families

| Base class | Entity constraint | Endpoints |
| --- | --- | --- |
| `ReadOnlyController<E>` | `Entity` | `GET /{id}`, `GET /` |
| `CrudController<E>` | `Entity` | the above + `POST /`, `PUT /{id}`, `DELETE /{id}` |
| `UserEntityReadOnlyController<UE>` | `UserEntity` | ownership-filtered reads |
| `UserEntityCrudController<UE>` | `UserEntity` | ownership-checked CRUD |
| `EnumController<TEnum>` | `Enum` | `GET /` returning `EnumItem { Id, Value }` |

Matching interfaces live in `Abstractions/` (`ICrudController<E>`, `IUserEntityCrudController<UE>`, …).

Usage:

```csharp
public class ProductsController : CrudController<Product>
{
    public ProductsController(IService<Product> service) : base(service) { }
}
```

All actions are `virtual` — override to add behavior, and call `base` unless replacing it outright.

## Request and response shape

- `GET /` takes `[FromQuery] QueryParameters` and returns `QueryResponse<E>`. See [querying.md](querying.md).
- `PUT /{id}` loads the existing entity, copies its `Id` onto the incoming body, then updates.
- `EnumController` also sets an `X-Total-Count` header.

## Exception to status code mapping

Controllers catch `TStuff.Domain.Exceptions` types and translate them:

| Exception | Result |
| --- | --- |
| `BadRequestException` | `400` with the message |
| `NotAuthorizedException` | `401` |
| entity not found | `404` |

`ForbiddenException`, `NotFoundException` and `ServiceUnavailableException` exist in the domain but are not mapped by these controllers — a consuming app needs its own exception middleware for those.

## Registration

`AddTStuffControllers()` exists but is currently a **no-op**, and its file declares namespace `TStuff.WebApi` rather than `TStuff.Presentation.WebApi`. Controllers are discovered by ASP.NET Core's normal `AddControllers()`; no TStuff-specific registration is required today.
