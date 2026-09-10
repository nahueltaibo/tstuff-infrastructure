using System.Net;
using System.Text;

namespace TStuff.Auth0.Tests
{
    /// <summary>
    /// Stands in for a real Auth0 tenant. Returns real-shaped Auth0 API responses so the
    /// SDK's own deserialization pipeline (the one that broke on an incoherent package graph) runs for real.
    /// </summary>
    internal sealed class FakeAuth0HttpMessageHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = request.RequestUri?.AbsolutePath ?? string.Empty;

            if (path.Contains("oauth/token", StringComparison.OrdinalIgnoreCase))
            {
                return Task.FromResult(JsonResponse("""
                    { "access_token": "fake-access-token", "token_type": "Bearer", "expires_in": 86400 }
                    """));
            }

            // "locale" carries [JsonConverter(typeof(StringOrObjectAsStringConverter))] on
            // Auth0.ManagementApi.Models.User — the exact converter that threw InvalidCastException in production.
            const string userJson = """
                {
                  "user_id": "auth0|fake-user",
                  "email": "user@example.com",
                  "name": "Fake User",
                  "nickname": "fakeuser",
                  "picture": "https://example.com/avatar.png",
                  "locale": "en-US",
                  "email_verified": true,
                  "phone_verified": false,
                  "created_at": "2024-01-01T00:00:00.000Z",
                  "last_login": "2024-01-01T00:00:00.000Z",
                  "last_ip": "127.0.0.1",
                  "logins_count": 3
                }
                """;

            if (path.EndsWith("api/v2/users", StringComparison.OrdinalIgnoreCase))
            {
                return Task.FromResult(JsonResponse($"[{userJson}]"));
            }

            if (path.Contains("api/v2/users/", StringComparison.OrdinalIgnoreCase))
            {
                return Task.FromResult(JsonResponse(userJson));
            }

            throw new InvalidOperationException($"Unexpected request to {request.RequestUri}.");
        }

        private static HttpResponseMessage JsonResponse(string json)
            => new(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
    }
}
