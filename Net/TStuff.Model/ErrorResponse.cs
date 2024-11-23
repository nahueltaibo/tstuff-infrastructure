namespace TStuff.Model
{
    public class ErrorResponse
    {
        public string Message { get; set; } = string.Empty;
        public IDictionary<string, string>? Errors { get; set; }
    }
} 