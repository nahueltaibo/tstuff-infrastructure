namespace TStuff.Domain.Exceptions
{
    public class NotFoundException : Exception
    {
        public NotFoundException()
        {
        }

        public NotFoundException(string? message) : base(message)
        {
        }

        public static void ThrowIfNull(object? obj, string message)
        {
            if (obj == null)
            {
                throw new NotFoundException(message);
            }
        }
    }
}
