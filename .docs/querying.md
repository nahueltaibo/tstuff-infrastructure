# Querying

`QueryParameters` is the single query contract, bound from the query string by the generic controllers and consumed by the services.

```csharp
public class QueryParameters
{
    public int? Page { get; set; } = 1;        // DefaultPage
    public int? PageSize { get; set; } = 20;   // DefaultPageSize
    public string? SearchTerm { get; set; }
    public string? Filter { get; set; }        // JSON
    public string? Sort { get; set; }          // JSON
}
```

Responses are wrapped:

```csharp
QueryResponse<E> { IEnumerable<E> Data; QueryResponseMetadata Metadata; }
QueryResponseMetadata { int Page; int PageSize; int TotalPages; long TotalItems; }
```

## Pipeline

Implemented by the `IQueryable` extensions in `TStuff.Application/Extensions/ExpressionHelper.cs`, applied in this order:

1. `ApplySearchTerm`
2. `ApplyFiltering`
3. `ApplySorting`
4. count — total is taken **before** paging
5. `ApplyPaging`
6. materialize, then decrypt `[Encrypted]` properties

Everything up to step 4 is expression-tree work, so it executes in the database.

Steps 4 and 6 are the two database round trips, and both are awaited. The services run them through
`IReadOnlyRepository<E>.TryCountAsync` / `TryMaterializeAsync`, which the shipped Postgres and Mongo
repositories implement with their provider's async operators. A repository that reports it cannot execute
the query asynchronously (a `null` return) gets a synchronous `Count()` / `ToList()` fallback instead, so
results are identical either way — see [data-access.md](data-access.md#async-materialization).

`UserEntityReadOnlyService<UE>` composes `IAuthorizer<UE>.ApplyAuthorizationFilter` into the queryable
before step 4, so the count only ever sees rows the caller is allowed to read.

## Search

`SearchTerm` is split on spaces and matched with `Contains` (lowercased) against every property marked `[QuickSearchable]`, OR-ed together. Entities with no `[QuickSearchable]` property ignore the term.

## Filter

JSON array, camelCase, in the `filter` query parameter:

```json
[{ "property": "Name", "value": "widget", "operation": "contains" }]
```

Operations:

| `operation` | Behavior |
| --- | --- |
| `contains` | string only; a multi-word value is split and each word must match |
| `in` | `value` must be a non-empty array whose element type matches the property (string or numeric) |
| anything else / omitted | equality |

Malformed filter JSON is swallowed and treated as "no filter". A bad property name or a type mismatch throws.

## Sort

JSON array in the `sort` query parameter:

```json
[{ "property": "CreatedOn", "order": "desc" }]
```

`order` must be `asc` or `desc`; the property is resolved case-insensitively. Invalid values throw `NotSupportedException`. Multiple entries chain into `ThenBy`.

## Caveats

- `[Encrypted]` properties are decrypted after materialization, so they cannot be filtered, searched, or sorted server-side.
- The count runs a separate database round trip on every paged query, on top of the one that fetches the page. It is awaited rather than blocking, but it is still a second round trip.
