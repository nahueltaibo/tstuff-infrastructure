namespace TStuff.Model.Exceptions
{
    public class ValidationException : Exception
    {
        public ValidationException(string message) : base(message)
        {
        }

        public ValidationException(string entityType, string propertyName, string message)
            : base($"Validation failed for {entityType}.{propertyName}: {message}")
        {
        }

        public ValidationException(string entityType, IDictionary<string, string> validationErrors)
            : base($"Validation failed for {entityType}: {string.Join(", ", validationErrors.Select(e => $"{e.Key}: {e.Value}"))}")
        {
            ValidationErrors = validationErrors;
        }

        public IDictionary<string, string>? ValidationErrors { get; }
    }
} 