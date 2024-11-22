using System.Text.Json;
using System.Text.Json.Serialization;
using TStuff.Data.Repositories.Abstractions;
using TStuff.Logic.Abstractions.Operations;
using TStuff.Logic.Extensions;
using TStuff.Model.Data;
using TStuff.Model.Queries;

namespace TStuff.Logic.EntityOperations
{
    public class QueryOperation<TEntity> : IQueryOperation<TEntity> where TEntity : Entity
    {
        protected readonly IQueryRepository<TEntity> queryRepository;

        public QueryOperation(
            IQueryRepository<TEntity> query)
        {
            queryRepository = query;
        }

        public virtual async Task<QueryResponse<TEntity>> QueryAsync(QueryParameters? parameters = null)
        {
            // Set default query parameters if not provided
            parameters ??= new QueryParameters();

            // Get IQueryable of entities
            var query = queryRepository.GetAll();

            // Apply search term if provided
            if (!string.IsNullOrEmpty(parameters.SearchTerm))
            {
                query = query.ApplySearchTerm(parameters.SearchTerm);
            }

            // Apply filters if provided
            if (!string.IsNullOrEmpty(parameters.Filter))
            {
                var filters = DeserializeFilters(parameters.Filter);
                query = query.ApplyFiltering(filters);
            }

            // Apply sorting if provided
            if (!string.IsNullOrEmpty(parameters.Sort))
            {
                var sorts = DeserializeSort(parameters.Sort);
                query = query.ApplySorting(sorts);
            }

            // Get total count before pagination
            var totalCount = query.Count();

            // Apply pagination
            var pageSize = parameters.PageSize ?? QueryParameters.DefaultPageSize;
            var page = parameters.Page ?? QueryParameters.DefaultPage;
            query = query.Skip((page - 1) * pageSize).Take(pageSize);

            // Execute query to retrieve paginated data
            var data = query.ToList();

            // Construct and return QueryResponse
            return await Task.FromResult(new QueryResponse<TEntity>
            {
                Data = data,
                Metadata = new QueryResponseMetadata
                {
                    Page = page,
                    PageSize = pageSize,
                    TotalItems = totalCount,
                    TotalPages = (int)Math.Ceiling(totalCount / (float)pageSize)
                }
            });
        }

        protected IList<Filter> DeserializeFilters(string? filterString)
        {
            var filter = new List<Filter>();
            if (filterString != null)
            {
                try
                {
                    var options = new JsonSerializerOptions
                    {
                        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                        Converters = { new FilterValueConverter() }
                    };
                    filter.AddRange(JsonSerializer.Deserialize<List<Filter>>(filterString, options));
                }
                catch (Exception)
                {
                    // Invalid filter, just ignore it
                }
            }
            return filter;
        }

        protected IEnumerable<Sort> DeserializeSort(string? sortString)
        {
            var sort = new List<Sort>();
            if (sortString != null)
            {
                try
                {
                    var options = new JsonSerializerOptions
                    {
                        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) } // Optional: convert enum strings to camelCase
                    };
                    sort.AddRange(JsonSerializer.Deserialize<List<Sort>>(sortString, options));
                }
                catch (Exception)
                {
                    // Invalid filter, just ignore it
                }
            }
            return sort;
        }
    }


    public class FilterValueConverter : JsonConverter<object?>
    {
        public override object? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            return reader.TokenType switch
            {
                JsonTokenType.String => reader.GetString(),
                JsonTokenType.Number => ReadNumber(ref reader),
                JsonTokenType.True or JsonTokenType.False => reader.GetBoolean(),
                JsonTokenType.StartArray => JsonSerializer.Deserialize<object[]>(ref reader, options),
                _ => throw new JsonException($"Unsupported token type {reader.TokenType}")
            };
        }

        private object ReadNumber(ref Utf8JsonReader reader)
        {
            if (reader.TryGetInt32(out int intValue))
                return intValue;
            if (reader.TryGetDouble(out double doubleValue))
                return doubleValue;
            if (reader.TryGetDecimal(out decimal decimalValue))
                return decimalValue;

            throw new JsonException("Unsupported number format");
        }

        public override void Write(Utf8JsonWriter writer, object? value, JsonSerializerOptions options)
        {
            throw new NotImplementedException();
        }
    }
}