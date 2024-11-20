using MailKit.Net.Smtp;
using Microsoft.Extensions.Options;
using MimeKit;
using TStuff.Notifications.Configuration;
using TStuff.Notifications.Models;

namespace TStuff.Notifications.Email.Providers.Smtp
{
    public class SmtpEmailSender : IEmailSender
    {
        private readonly SmtpOptions smtpSettings;

        public SmtpEmailSender(IOptions<SmtpOptions> smtpSettings)
        {
            this.smtpSettings = smtpSettings.Value;
        }

        public async Task SendAsync(Models.Email email)
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(email.From.Name, email.From.Email));
            
            foreach (var recipient in email.To)
            {
                message.To.Add(new MailboxAddress(recipient.Name, recipient.Email));
            }
            
            message.Subject = email.Subject;
            
            if (email.IsHtml)
            {
                var builder = new BodyBuilder();
                builder.HtmlBody = email.Body;
                message.Body = builder.ToMessageBody();
            }
            else
            {
                message.Body = new TextPart("plain")
                {
                    Text = email.Body
                };
            }

            AddAuditEmail(message);

            using (var client = new SmtpClient())
            {
                await client.ConnectAsync(smtpSettings.Host, smtpSettings.Port, smtpSettings.Ssl);

                if (!string.IsNullOrEmpty(smtpSettings.Username))
                {
                    await client.AuthenticateAsync(smtpSettings.Username, smtpSettings.Password);
                }

                await client.SendAsync(message);
                await client.DisconnectAsync(true);
            }
        }

        private void AddAuditEmail(MimeMessage message)
        {
            if (!string.IsNullOrWhiteSpace(smtpSettings.AuditEmail))
            {
                message.Bcc.Add(new MailboxAddress("Audit", smtpSettings.AuditEmail));
            }
        }
    }
}