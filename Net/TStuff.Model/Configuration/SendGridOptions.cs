#nullable disable warnings
namespace TStuff.Model.Configuration
{
	public class SendGridOptions
	{
		public string ApiKey { get; set; }

        /// <summary>
        /// If present, all emails will be sent to this address as bcc
        /// </summary>
        public string? AuditEmail { get; set; }
    }
}
