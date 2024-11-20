namespace TStuff.Notifications.Email.Providers.Smtp
{
    public interface ISmtpClient
    {
        Task<SmtpResponse> SendAsync(SmtpMessage message, CancellationToken cancellationToken = default);
    }
} 