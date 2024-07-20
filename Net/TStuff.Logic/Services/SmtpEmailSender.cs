using MailKit.Net.Smtp;
using Microsoft.Extensions.Options;
using MimeKit;
using TStuff.Logic.Services.Abstractions;
using TStuff.Model.Configuration;
using TStuff.Model.Emails;

namespace TStuff.Logic.Services
{
    public class SmtpEmailSender : IEmailSender
    {
        private readonly EmailOptions emailSettings;

        public SmtpEmailSender(IOptions<EmailOptions> emailSettings)
        {
            this.emailSettings = emailSettings.Value;
        }

        public async Task SendEmailAsync(string subject, string body, MailBox from, IList<MailBox> to, IList<MailBox> cc = null, IList<MailBox> bcc = null, bool isHtml = true)
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(from.Name, from.Email));
            foreach (var recipient in to)
            {
                message.To.Add(new MailboxAddress(recipient.Name, recipient.Email));
            }
            message.Subject = subject;
            if (isHtml)
            {
                var builder = new BodyBuilder();
                builder.HtmlBody = body;
                message.Body = builder.ToMessageBody();
            }
            else
            {
                message.Body = new TextPart("html")
                {
                    Text = body
                };
            }

            AddAuditEmail(message);

            using (var client = new SmtpClient())
            {
                client.Connect(emailSettings.Smtp.Host, emailSettings.Smtp.Port, emailSettings.Smtp.Ssl);

                // Note: only needed if the SMTP server requires authentication
                client.Authenticate(emailSettings.Smtp.Username, emailSettings.Smtp.Password);

                await client.SendAsync(message);

                client.Disconnect(true);
            }
        }

        private void AddAuditEmail(MimeMessage message)
        {
            if (!string.IsNullOrWhiteSpace(emailSettings.AuditEmail))
            {
                message.Bcc.Add(new MailboxAddress("Audit", emailSettings.AuditEmail));
            }
        }
    }
}
