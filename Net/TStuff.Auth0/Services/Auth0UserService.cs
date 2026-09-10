using Auth0.AuthenticationApi;
using Auth0.AuthenticationApi.Models;
using Auth0.ManagementApi;
using Auth0.ManagementApi.Models;
using Microsoft.Extensions.Options;
using TStuff.Domain.Queries;
using TStuff.Auth0.Configuration;
using Auth0User = Auth0.ManagementApi.Models.User;
using User = TStuff.Domain.User;
using TStuff.Application.Abstractions.Services;

namespace TStuff.Auth0.Services
{
    public class Auth0UserService : IUserService
    {
        private readonly Auth0Options auth0Options;
        private readonly Lazy<Task<string>> managementApiToken;

        public Auth0UserService(IOptions<Auth0Options> auth0options)
        {
            auth0Options = auth0options.Value;
            managementApiToken = new Lazy<Task<string>>(() => GetManagementApiToken(auth0Options));
        }

        public async Task<User?> GetByXRefCodeAsync(string xRefCode)
        {
            var client = CreateManagementApiClient(await managementApiToken.Value);
            var user = await client.Users.GetAsync(xRefCode);
            return MapToUser(user);
        }

        public async Task<QueryResponse<User>> GetAllAsync(int? page = 1)
        {
            var client = CreateManagementApiClient(await managementApiToken.Value);
            var result = await client.Users.GetAllAsync(new GetUsersRequest());

            var response = new QueryResponse<User>
            {
                Data = result.Select(MapToUser),
                Metadata = new QueryResponseMetadata
                {
                    Page = result.Paging != null ? result.Paging.Start / result.Paging.Limit : 1,
                    TotalItems = result.Paging != null ? result.Paging.Total : result.Count,
                    TotalPages = result.Paging != null ? result.Paging.Total / result.Paging.Limit : 1
                }
            };

            return response;
        }

        private User MapToUser(Auth0User user)
        {
            return new User
            {
                Id = user.UserId,
                XRefCode = user.UserId,
                Name = user.FullName,
                FullName = user.FullName,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber,
                Picture = user.Picture,
                CreatedAt = user.CreatedAt,
                LastIpAddress = user.LastIpAddress,
                LastLogin = user.LastLogin,
                LoginsCount = user.LoginsCount?.ToString(),
                EmailVerified = user.EmailVerified,
                PhoneVerified = user.PhoneVerified
            };
        }

        private async Task<string> GetManagementApiToken(Auth0Options auth0Options)
        {
            var authApiClient = CreateAuthenticationApiClient();
            var tokenResponse = await authApiClient.GetTokenAsync(new ClientCredentialsTokenRequest
            {
                ClientId = auth0Options.ManagementApiClientId,
                ClientSecret = auth0Options.ManagementApiClientSecret,
                Audience = auth0Options.ManagementApiAudience,
            });

            return tokenResponse.AccessToken;
        }

        // Virtual so tests can point the SDK clients at a fake HTTP backend instead of a real Auth0 tenant.
        protected virtual AuthenticationApiClient CreateAuthenticationApiClient()
            => new(auth0Options.TenantDomain);

        protected virtual ManagementApiClient CreateManagementApiClient(string accessToken)
            => new(accessToken, auth0Options.TenantDomain);
    }
}
