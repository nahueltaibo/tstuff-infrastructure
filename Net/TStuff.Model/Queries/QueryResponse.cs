using TStuff.Model.Data;

namespace TStuff.Model.Queries
{
    public class QueryResponse<T> where T : Document
    {
        public IEnumerable<T> Data { get; set; } = new List<T>();

        public ResponseMetadata Metadata { get; set; }
    }
}
