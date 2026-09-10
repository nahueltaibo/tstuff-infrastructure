using Auth0.AuthenticationApi;
using Auth0.ManagementApi;
using Microsoft.Extensions.Options;
using TStuff.Auth0.Configuration;
using TStuff.Auth0.Services;

namespace TStuff.Auth0.Tests
{
    /// <summary>
    /// Points the real Auth0 SDK clients at a fake HTTP backend instead of a live tenant,
    /// via the protected factory seams on <see cref="Auth0UserService"/>.
    /// </summary>
    internal sealed class FakeAuth0UserService : Auth0UserService
    {
        // The domain-string SDK constructors append these suffixes themselves; the Uri-based
        // constructors used here for testing do not, so they must be supplied explicitly.
        private static readonly Uri FakeAuthenticationBaseUri = new("https://fake-tenant.example.com");
        private static readonly Uri FakeManagementBaseUri = new("https://fake-tenant.example.com/api/v2/");

        private readonly HttpClient httpClient;

        public FakeAuth0UserService(IOptions<Auth0Options> auth0options, HttpClient httpClient)
            : base(auth0options)
        {
            this.httpClient = httpClient;
        }

        protected override AuthenticationApiClient CreateAuthenticationApiClient()
            => new(FakeAuthenticationBaseUri, new HttpClientAuthenticationConnection(httpClient));

        protected override ManagementApiClient CreateManagementApiClient(string accessToken)
            => new(accessToken, FakeManagementBaseUri, new HttpClientManagementConnection(httpClient));
    }
}
