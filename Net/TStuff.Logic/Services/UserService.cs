using Auth0.AuthenticationApi;
using Auth0.AuthenticationApi.Models;
using Auth0.ManagementApi;
using Auth0.ManagementApi.Models;
using Microsoft.Extensions.Options;
using TStuff.Logic.Services.Abstractions;
using TStuff.Model.Configuration;
using TStuff.Model.Queries;
using User = TStuff.Model.User;

namespace TStuff.Logic.Services
{
    public class UserService : IUserService
    {
        private readonly Auth0Options auth0Options;
        private readonly string managementApiToken;

        public UserService(IOptions<Auth0Options> auth0options)
        {
            auth0Options = auth0options.Value;

            managementApiToken = GetManagementApiToken(auth0Options).Result;
        }

        public async Task<User?> GetByXRefCodeAsync(string xRefCode)
        {
            // Create an Auth0 Management API client

            var client = new ManagementApiClient(managementApiToken, auth0Options.Domain);

            // Get the user details for a specific user
            var user = await client.Users.GetAsync(xRefCode);

            return MapToUser(user);
        }

        public async Task<QueryResponse<User>> GetAllAsync(int? page = 1)
        {
            var client = new ManagementApiClient(managementApiToken, auth0Options.Domain);

            // Get the user details for a specific user
            var result = await client.Users.GetAllAsync(new GetUsersRequest());

            var response = new QueryResponse<User>
            {
                Data = result.Select(MapToUser),
                Metadata = new ResponseMetadata
                {
                    Page = result.Paging.Start / result.Paging.Limit,
                    TotalItems = result.Paging.Total,
                    TotalPages = result.Paging.Total / result.Paging.Limit
                },

            };

            return response;
        }

        private User MapToUser(Auth0.ManagementApi.Models.User user)
        {
            return new User
            {
                // Id = user.UserId, //I dont have an int Id property as the user is not stored on my database
                XRefCode = user.UserId,
                Name = user.FullName,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber,
                Picture = user.Picture,
                CreatedAt = user.CreatedAt,
                LastIpAddress = user.LastIpAddress,
                LastLogin = user.LastLogin,
                LoginsCount = user.LoginsCount,
                EmailVerified = user.EmailVerified,
                PhoneVerified = user.PhoneVerified
            };
        }

        private async Task<string> GetManagementApiToken(Auth0Options auth0Options)
        {
            var authApiClient = new AuthenticationApiClient(auth0Options.Domain);

            // Call the GetTokenAsync method with your APIv2 client ID, client secret, and the audience value of your Management API
            var tokenResponse = await authApiClient.GetTokenAsync(new ClientCredentialsTokenRequest
            {
                ClientId = auth0Options.ManagementApiClientId,
                ClientSecret = auth0Options.ManagementApiClientSecret,
                Audience = $"https://{auth0Options.Domain}/api/v2/",
            });

            return tokenResponse.AccessToken;
        }
    }
}
