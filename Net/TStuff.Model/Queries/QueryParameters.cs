namespace TStuff.Model.Queries
{
	public class QueryParameters
	{
		public const int DefaultPage = 1;
		public const int DefaultPageSize = 20;

		//filter=%7B%7D&page=2&pageSize=10&sortBy=id&sortOrder=ASC

		public int? Page { get; set; } = 1;

		public int? PageSize { get; set; } = DefaultPageSize;

		public string? SortBy { get; set; }

		public string? SortOrder { get; set; }

		public string? Filter { get; set; }

		//FilterDefinition<D> Filter { get; set; }

		//SortDefinition<D> Sort { get; set; }
	}
}
