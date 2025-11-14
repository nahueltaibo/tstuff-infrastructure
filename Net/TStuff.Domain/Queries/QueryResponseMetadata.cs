namespace TStuff.Domain.Queries
{
    public class QueryResponseMetadata
    {
        public int Page { get; set; }

        public int PageSize { get; set; }

        public int TotalPages { get; set; }

        public long TotalItems { get; set; }
    }
}
