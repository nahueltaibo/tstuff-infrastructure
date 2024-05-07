using System.Linq.Expressions;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using TStuff.Model.Attributes;
using TStuff.Model.Data;
using TStuff.Model.Queries;

namespace TStuff.Logic.Services
{
    public abstract class BaseReadOnlyService<E> where E : Entity
    {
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
                        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) } // Optional: convert enum strings to camelCase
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
}
