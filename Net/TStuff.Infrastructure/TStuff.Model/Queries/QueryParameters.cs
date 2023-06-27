namespace TStuff.Model.Queries
{
	public class QueryParameters
	{
		public const int DefaultPageSize = 10;

		/*
		 { pagination: { page: {int} , perPage: {int} }, sort: { field: {string}, order: {string} }, filter: {Object}, meta: {Object} }
		 */

		public Pagination? Pagination { get; set; } = new Pagination { Page = 1, PerPage = DefaultPageSize };

		public SortDescription? Sort { get; set; }

		public string? Filter { get; set; }
	}

	public class SortDescription
	{
		public string Field { get; set; }

		public string Order { get; set; }
	}

	public class Pagination
	{
		public int Page { get; set; }
		public int PerPage { get; set; }
	}
}
