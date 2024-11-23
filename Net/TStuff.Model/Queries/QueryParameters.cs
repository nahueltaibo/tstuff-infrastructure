namespace TStuff.Model.Queries
{
    public class QueryParameters
    {
        public const int DefaultPage = 1;
        public const int DefaultPageSize = 20;

        public int? Page { get; set; } = DefaultPage;

        public int? PageSize { get; set; } = DefaultPageSize;

        public string? SearchTerm { get; set; }

        public string? Filter { get; set; }

        public string? Sort { get; set; }
    }

    public class Filter
    {
        public string? Property { get; set; }

        public object? Value { get; set; } // Will be deserialized to the proper type

        public string? Operation { get; set; }
    }

    public class Sort
    {
        public string? Property { get; set; }

        public string? Direction { get; set; }
    }

    public class FilterOperation
    {
        public const string Equal = "eq";
    }
}
