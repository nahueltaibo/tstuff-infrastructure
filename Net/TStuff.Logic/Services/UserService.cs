using Auth0.AuthenticationApi;
using Auth0.AuthenticationApi.Models;
using Auth0.ManagementApi;
using Microsoft.Extensions.Options;
using TStuff.Model;
using TStuff.Model.Configuration;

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

		public async Task<User> GetByIdAsync(string id)
		{
			// Create an Auth0 Management API client

			var client = new ManagementApiClient(managementApiToken, auth0Options.Domain);

			// Get the user details for a specific user
			var user = await client.Users.GetAsync(id);

			return new User
			{
				Id = user.UserId,
				Name = user.FullName,
				Email = user.Email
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
