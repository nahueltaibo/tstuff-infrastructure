namespace TStuff.Model.Queries
{
    public class RequestParams
    {
        public const int DefaultPage = 1;
        public const int DefaultPageSize = 20;


        public int? Page { get; set; } = DefaultPage;

        public int? PageSize { get; set; } = DefaultPageSize;

        public string? Filter { get; set; } = null;

        public string? SortBy { get; set; } = null;

        public string? SortOrder { get; set; } = "desc";
    }
}
