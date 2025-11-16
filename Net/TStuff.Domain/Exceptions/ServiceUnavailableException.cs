namespace TStuff.Domain.Exceptions
{
    public class ServiceUnavailableException : Exception
    {
        public ServiceUnavailableException()
        {
        }

        public ServiceUnavailableException(string? message) : base(message)
        {
        }
    }
}
