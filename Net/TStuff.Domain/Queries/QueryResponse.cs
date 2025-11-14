using TStuff.Domain.Data;

namespace TStuff.Domain.Queries
{
    public class QueryResponse<T> where T : Entity
    {
        public IEnumerable<T> Data { get; set; } = new List<T>();

        public QueryResponseMetadata Metadata { get; set; }
    }
}
