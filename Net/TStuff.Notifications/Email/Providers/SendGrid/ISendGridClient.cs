using SendGrid;
using SendGrid.Helpers.Mail;

namespace TStuff.Notifications.Email.Providers.SendGrid
{
    public interface ISendGridClient
    {
        Task<Response> SendEmailAsync(SendGridMessage message, CancellationToken cancellationToken = default);
    }
} 