#nullable disable warnings
namespace TStuff.Model.Configuration
{
	public class Auth0Options
	{
		public string Domain { get; set; }

		public string Audience { get; set; }

		public string ClientId { get; set; }

		public string ManagementApiClientId { get; set; }

		public string ManagementApiClientSecret { get; set; }
	}
}
