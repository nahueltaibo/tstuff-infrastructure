#nullable disable warnings

using TStuff.Model.Data;

namespace TStuff.Model
{
	public class User : Document
	{
		public string Name { get; set; }

		public string FullName { get; set; }

		public string Email { get; set; }

		public string PhoneNumber { get; set; }

		public string Picture { get; set; }

		public DateTime? CreatedAt { get; set; }

		public string LastIpAddress { get; set; }

		public DateTime? LastLogin { get; set; }

		public string LoginsCount { get; set; }

		public bool? EmailVerified { get; set; }

		public bool? PhoneVerified { get; set; }
	}
}
