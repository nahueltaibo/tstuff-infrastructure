using System.Text.Json;
using System.Text.Json.Serialization;
using TStuff.Application.Abstractions.Data.Repositories;
using TStuff.Domain.Entities;
using TStuff.Domain.Queries;

namespace TStuff.Application.Services
{
    public abstract class BaseReadOnlyService<E> where E : Entity
    {
        /// <summary>
        /// Counts <paramref name="query"/> through the repository's asynchronous path, falling back to
        /// the synchronous <c>Count()</c> when the repository reports it did not materialize the query
        /// asynchronously (a <c>null</c> result).
        /// </summary>
        protected static async Task<int> CountAsync(IReadOnlyRepository<E> repository, IQueryable<E> query, CancellationToken cancellationToken = default)
        {
            var pending = repository.TryCountAsync(query, cancellationToken);

            // A repository double from a mocking framework can hand back a null Task rather than a
            // completed one; treat that the same as "not handled" instead of dereferencing it.
            int? result = pending is null ? null : await pending;

            return result ?? query.Count();
        }

        /// <summary>
        /// Materializes <paramref name="query"/> through the repository's asynchronous path, falling back
        /// to the synchronous <c>ToList()</c> when the repository reports it did not materialize the query
        /// asynchronously (a <c>null</c> result).
        /// </summary>
        protected static async Task<List<E>> MaterializeAsync(IReadOnlyRepository<E> repository, IQueryable<E> query, CancellationToken cancellationToken = default)
        {
            var pending = repository.TryMaterializeAsync(query, cancellationToken);

            List<E>? result = pending is null ? null : await pending;

            return result ?? query.ToList();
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
            if (reader.TokenType == JsonTokenType.String)
            {
                return reader.GetString();
            }
            else if (reader.TokenType == JsonTokenType.Number)
            {
                if (typeToConvert == typeof(int))
                {
                    return reader.GetInt32();
                }
                else if (typeToConvert == typeof(double))
                {
                    return reader.GetDouble();
                }
                else if (typeToConvert == typeof(decimal))
                {
                    return reader.GetDecimal();
                }
                else
                {
                    throw new JsonException($"Unsupported type {typeToConvert}");
                }
            }
            else if (reader.TokenType == JsonTokenType.True || reader.TokenType == JsonTokenType.False)
            {
                return reader.GetBoolean();
            }
            else if (reader.TokenType == JsonTokenType.StartArray)
            {
                return JsonSerializer.Deserialize<object[]>(ref reader, options);
            }
            else
            {
                // Handle other types if needed
                throw new JsonException($"Unsupported token type {reader.TokenType}");
            }
        }

        public override void Write(Utf8JsonWriter writer, object? value, JsonSerializerOptions options)
        {
            throw new NotImplementedException();
        }
    }
}
