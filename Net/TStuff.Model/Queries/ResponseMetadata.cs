namespace TStuff.Model.Queries
{
    public class ResponseMetadata
    {
        public int Page { get; set; }

        public int PageSize { get; set; }

        public int TotalPages { get; set; }

        public long TotalItems { get; set; }
    }
}