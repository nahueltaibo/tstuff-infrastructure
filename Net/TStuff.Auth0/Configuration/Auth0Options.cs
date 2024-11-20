namespace TStuff.Auth0.Configuration
{
    public class Auth0Options
    {
        public string Domain { get; set; } = string.Empty;

        public string Audience { get; set; } = string.Empty;

        public string ClientId { get; set; } = string.Empty;

        public string ManagementApiClientId { get; set; } = string.Empty;

        public string ManagementApiClientSecret { get; set; } = string.Empty;
    }
} 