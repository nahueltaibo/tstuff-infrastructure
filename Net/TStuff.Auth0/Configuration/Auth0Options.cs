namespace TStuff.Auth0.Configuration
{
    public class Auth0Options
    {
        /// <summary>
        /// The domain to use for the Auth0 authentication
        /// </summary>
        public string Domain { get; set; } = string.Empty;

        /// <summary>
        /// The domain to use for the Auth0 management API
        /// </summary>
        public string TenantDomain { get; set; }

        public string Audience { get; set; } = string.Empty;

        public string ClientId { get; set; } = string.Empty;

        public string ManagementApiAudience { get; set; } = string.Empty;

        public string ManagementApiClientId { get; set; } = string.Empty;

        public string ManagementApiClientSecret { get; set; } = string.Empty;
    }
}
