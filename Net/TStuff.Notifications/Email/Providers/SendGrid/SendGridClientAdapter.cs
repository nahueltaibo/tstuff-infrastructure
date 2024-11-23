using SendGrid;
using SendGrid.Helpers.Mail;

namespace TStuff.Notifications.Email.Providers.SendGrid
{
    public class SendGridClientAdapter : ISendGridClient
    {
        private readonly SendGridClient _client;

        public SendGridClientAdapter(string apiKey)
        {
            _client = new SendGridClient(apiKey);
        }

        public async Task<Response> SendEmailAsync(SendGridMessage message, CancellationToken cancellationToken = default)
        {
            return await _client.SendEmailAsync(message, cancellationToken);
        }
    }
} 