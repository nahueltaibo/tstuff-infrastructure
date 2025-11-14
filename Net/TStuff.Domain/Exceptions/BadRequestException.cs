namespace TStuff.Domain.Exceptions
{
	public class BadRequestException : Exception
	{
		public BadRequestException()
		{
		}

		public BadRequestException(string? message) : base(message)
		{
		}
	}
}
