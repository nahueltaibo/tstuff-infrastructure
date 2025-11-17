using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using TStuff.Notifications.Email;
using TStuff.Notifications.Smtp.Configuration;

namespace TStuff.Notifications.Smtp
{
    public class SmtpEmailSender : IEmailSender
    {
        private readonly SmtpOptions _smtpOptions;

        public SmtpEmailSender(IOptions<SmtpOptions> smtpOptions)
        {
            _smtpOptions = smtpOptions.Value;
            _smtpOptions.Validate();
        }

        public async Task SendAsync(Models.Email email)
        {
            if (email == null)
                throw new ArgumentNullException(nameof(email));

            if (email.To == null || !email.To.Any())
                throw new ArgumentException("Email must have at least one recipient", nameof(email));

            var message = CreateMimeMessage(email);

            using var client = new SmtpClient();
            try
            {
                // Connect to SMTP server
                await client.ConnectAsync(_smtpOptions.Host, _smtpOptions.Port, 
                    _smtpOptions.UseSsl ? SecureSocketOptions.StartTls : SecureSocketOptions.None);

                // Authenticate (only if credentials are provided)
                if (!string.IsNullOrWhiteSpace(_smtpOptions.Username) && 
                    !string.IsNullOrWhiteSpace(_smtpOptions.Password))
                {
                    await client.AuthenticateAsync(_smtpOptions.Username, _smtpOptions.Password);
                }

                // Send email
                await client.SendAsync(message);

                // Disconnect
                await client.DisconnectAsync(true);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    $"Failed to send email via SMTP to {_smtpOptions.Host}:{_smtpOptions.Port}", ex);
            }
        }

        private MimeMessage CreateMimeMessage(Models.Email email)
        {
            var message = new MimeMessage();

            // From
            if (email.From != null)
                message.From.Add(new MailboxAddress(email.From.Name, email.From.Email));

            // To
            foreach (var to in email.To)
                message.To.Add(new MailboxAddress(to.Name, to.Email));

            // Cc
            if (email.Cc != null)
            {
                foreach (var cc in email.Cc)
                    message.Cc.Add(new MailboxAddress(cc.Name, cc.Email));
            }

            // Bcc
            if (email.Bcc != null)
            {
                foreach (var bcc in email.Bcc)
                    message.Bcc.Add(new MailboxAddress(bcc.Name, bcc.Email));
            }

            // Subject
            message.Subject = email.Subject;

            // Body
            var bodyBuilder = new BodyBuilder();
            if (email.IsHtml)
                bodyBuilder.HtmlBody = email.Body;
            else
                bodyBuilder.TextBody = email.Body;

            message.Body = bodyBuilder.ToMessageBody();

            return message;
        }
    }
}
