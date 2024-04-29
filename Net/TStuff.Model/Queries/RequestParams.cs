namespace TStuff.Model.Queries
{
    public class RequestParams
    {
        public const int DefaultPage = 1;
        public const int DefaultPageSize = 20;


        public int? Page { get; set; } = DefaultPage;

        public int? PageSize { get; set; } = DefaultPageSize;

        public IList<Filter> Filter { get; set; } = new List<Filter>();

        public IList<Sort> Sort { get; set; } = new List<Sort>();
    }

    public class Filter
    {
        public string? Property { get; set; }

        public string? Value { get; set; }

        public string? Operation { get; set; }
    }

    public class Sort
    {
        public string? Property { get; set; }

        public string? Order { get; set; }
    }
}
