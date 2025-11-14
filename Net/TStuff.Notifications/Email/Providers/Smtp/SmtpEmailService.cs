using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using TStuff.Notifications.Configuration;
using TStuff.Notifications.Models;

namespace TStuff.Notifications.Email.Providers.Smtp
{
    public class SmtpEmailService : IEmailService
    {
        private readonly SmtpOptions smtpOptions;
        private readonly EmailOptions emailOptions;

        public SmtpEmailService(IOptions<EmailOptions> emailOptions, IOptions<SmtpOptions> smtpOptions)
        {
            ValidateEmailOptions(emailOptions);
            ValidateSmtpOptions(smtpOptions);

            this.emailOptions = emailOptions.Value;
            this.smtpOptions = smtpOptions.Value;
        }

        public async Task SendAsync(Models.Email email)
        {
            await SendEmailAsync(email);
        }

        public async Task SendNoReplyEmailAsync(Models.Email email)
        {
            email.From = new MailBox
            {
                Name = emailOptions.NoReplyName,
                Email = emailOptions.NoReplyEmail
            };

            await SendEmailAsync(email);
        }

        private async Task SendEmailAsync(Models.Email email)
        {
            using var client = new SmtpClient();

            try
            {
                // Determine secure socket options based on port and SSL settings
                SecureSocketOptions secureOptions = GetSecureSocketOptions();

                // Connect to SMTP server
                await client.ConnectAsync(smtpOptions.Host, smtpOptions.Port, secureOptions);

                // Authenticate if credentials provided
                if (!string.IsNullOrEmpty(smtpOptions.Username))
                {
                    await client.AuthenticateAsync(smtpOptions.Username, smtpOptions.Password);
                }

                // Create message
                var message = BuildMimeMessage(email);

                // Send email
                await client.SendAsync(message);
            }
            finally
            {
                if (client.IsConnected)
                {
                    await client.DisconnectAsync(true);
                }
            }
        }

        private SecureSocketOptions GetSecureSocketOptions()
        {
            // Port 465: SSL/TLS from connection start
            if (smtpOptions.Port == 465)
            {
                return SecureSocketOptions.SslOnConnect;
            }

            // Port 587: STARTTLS (starts as plain text, upgrades to TLS)
            if (smtpOptions.Port == 587 && smtpOptions.Ssl)
            {
                return SecureSocketOptions.StartTls;
            }

            // Other ports with SSL enabled
            if (smtpOptions.Ssl)
            {
                return SecureSocketOptions.SslOnConnect;
            }

            // No encryption
            return SecureSocketOptions.None;
        }

        private MimeMessage BuildMimeMessage(Models.Email email)
        {
            var message = new MimeMessage();

            // From
            message.From.Add(new MailboxAddress(email.From.Name, email.From.Email));

            // To
            if (email.To != null)
            {
                foreach (var mailbox in email.To)
                {
                    message.To.Add(new MailboxAddress(mailbox.Name, mailbox.Email));
                }
            }

            // Cc
            if (email.Cc != null)
            {
                foreach (var mailbox in email.Cc)
                {
                    message.Cc.Add(new MailboxAddress(mailbox.Name, mailbox.Email));
                }
            }

            // Bcc
            if (email.Bcc != null)
            {
                foreach (var mailbox in email.Bcc)
                {
                    message.Bcc.Add(new MailboxAddress(mailbox.Name, mailbox.Email));
                }
            }

            // Add audit email if configured
            if (!string.IsNullOrWhiteSpace(smtpOptions.AuditEmail))
            {
                message.Bcc.Add(new MailboxAddress("Audit", smtpOptions.AuditEmail));
            }

            // Subject
            message.Subject = email.Subject;

            // Body
            var bodyBuilder = new BodyBuilder();
            if (email.IsHtml)
            {
                bodyBuilder.HtmlBody = email.Body;
            }
            else
            {
                bodyBuilder.TextBody = email.Body;
            }
            message.Body = bodyBuilder.ToMessageBody();

            return message;
        }

        private static void ValidateEmailOptions(IOptions<EmailOptions> emailOptions)
        {
            if (emailOptions?.Value == null)
            {
                throw new ArgumentNullException(nameof(emailOptions), "Email options must be configured");
            }

            if (string.IsNullOrWhiteSpace(emailOptions.Value.NoReplyEmail))
            {
                throw new ArgumentException("NoReplyEmail must be configured", nameof(emailOptions));
            }
        }

        private static void ValidateSmtpOptions(IOptions<SmtpOptions> smtpOptions)
        {
            if (smtpOptions?.Value == null)
            {
                throw new ArgumentNullException(nameof(smtpOptions), "SMTP options must be configured");
            }

            if (string.IsNullOrWhiteSpace(smtpOptions.Value.Host))
            {
                throw new ArgumentException("SMTP host must be configured", nameof(smtpOptions));
            }

            if (smtpOptions.Value.Port <= 0)
            {
                throw new ArgumentException("SMTP port must be a valid port number (greater than 0)", nameof(smtpOptions));
            }
        }
    }
}
