using System.Text.Json;
using System.Text.Json.Serialization;
using TStuff.Data.Repositories.Abstractions;
using TStuff.Logic.Extensions;
using TStuff.Logic.Services.Abstractions;
using TStuff.Model.Data;
using TStuff.Model.Queries;

namespace TStuff.Logic.Services.EntityOperations
{
    public class EntityQuerierService<E> : IEntityQuerier<E> where E : Entity
    {
        private readonly IReadOnlyRepository<E> repository;

        public EntityQuerierService(IReadOnlyRepository<E> repository)
        {
            this.repository = repository;
        }

        public virtual async Task<QueryResponse<E>> QueryAsync(RequestParameters? parameters = null)
        {
            // Set default query parameters if not provided
            parameters ??= new RequestParameters();

            // Get IQueryable of entities
            var query = repository.GetAll();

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
            var pageSize = parameters.PageSize ?? RequestParameters.DefaultPageSize;
            var page = parameters.Page ?? RequestParameters.DefaultPage;
            query = query.Skip((page - 1) * pageSize).Take(pageSize);

            // Execute query to retrieve paginated data
            var data = query.ToList();

            // Construct and return QueryResponse
            return new QueryResponse<E>
            {
                Data = data,
                Metadata = new ResponseMetadata
                {
                    Page = page,
                    PageSize = pageSize,
                    TotalItems = totalCount,
                    TotalPages = (int)Math.Ceiling(totalCount / (float)pageSize)
                }
            };
        }

        protected virtual IList<Filter> DeserializeFilters(string filterString)
        {
            try
            {
                var options = new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                    Converters = { new FilterValueConverter() }
                };
                return JsonSerializer.Deserialize<List<Filter>>(filterString, options) ?? new List<Filter>();
            }
            catch (Exception)
            {
                return new List<Filter>();
            }
        }

        protected virtual IEnumerable<Sort> DeserializeSort(string sortString)
        {
            try
            {
                var options = new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                    Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
                };
                return JsonSerializer.Deserialize<List<Sort>>(sortString, options) ?? new List<Sort>();
            }
            catch (Exception)
            {
                return new List<Sort>();
            }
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