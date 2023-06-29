#nullable disable warnings
namespace TStuff.Model.Configuration
{
	public class SendGridSettings
	{
		public string ApiKey { get; set; }
		public string FromEmail { get; set; }
		public string FromName { get; set; }
		public string FromAddress { get; set; }
		public string FromCity { get; set; }
		public string FromZipCode { get; set; }
		public string FromState { get; set; }
	}
}
