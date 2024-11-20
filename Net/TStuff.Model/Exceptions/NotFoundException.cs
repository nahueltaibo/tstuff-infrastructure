namespace TStuff.Model.Exceptions
{
	public class NotFoundException : Exception
	{
		public NotFoundException(string message) : base(message)
		{
		}

		public NotFoundException(string entityType, string id) 
			: base($"{entityType} with ID {id} not found")
		{
		}

		public NotFoundException(string entityType, IEnumerable<string> ids) 
			: base($"One or more {entityType}s with IDs [{string.Join(", ", ids)}] not found")
		{
		}
	}
}
