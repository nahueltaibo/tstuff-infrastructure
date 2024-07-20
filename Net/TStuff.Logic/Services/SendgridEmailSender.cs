using Microsoft.Extensions.Options;
using SendGrid;
using SendGrid.Helpers.Mail;
using TStuff.Logic.Services.Abstractions;
using TStuff.Model.Configuration;
using TStuff.Model.Emails;

namespace TStuff.Logic.Services
{
    public class SendGridEmailSender : IEmailSender
    {
        private readonly string _apiKey;
        private readonly SendGridOptions sendGridSettings;

        public SendGridEmailSender(IOptions<SendGridOptions> sendGridSettings)
        {
            this.sendGridSettings = sendGridSettings.Value;
        }

        public async Task SendEmailAsync(Email email)
        {
            var client = new SendGridClient(sendGridSettings.ApiKey);

            var msg = new SendGridMessage
            {
                Subject = email.Subject,
                From = new EmailAddress(email.From.Email, email.From.Name)
            };

            if (email.IsHtml)
            {
                msg.HtmlContent = email.Body;
            }
            else
            {
                msg.PlainTextContent = email.Body;
            }

            // There must be at least one "to" email address
            msg.AddTos(ConvertToEmailAddress(email.To));

            if (email.Cc != null)
            {
                msg.AddCcs(ConvertToEmailAddress(email.Cc));
            }

            if (email.Bcc != null)
            {
                msg.AddBccs(ConvertToEmailAddress(email.Bcc));
            }

            if (sendGridSettings.AuditEmail != null)
            {
                msg.AddBcc(new EmailAddress(sendGridSettings.AuditEmail));
            }

            var response = await client.SendEmailAsync(msg);

            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException($"Unable to send email. Error Response body:\n{await response.Body.ReadAsStringAsync()}");
            }
        }


        private List<EmailAddress> ConvertToEmailAddress(IList<MailBox> mailBoxes)
        {
            var emailAddresses = new List<EmailAddress>();
            foreach (var mailbox in mailBoxes)
            {
                emailAddresses.Add(new EmailAddress(mailbox.Email, mailbox.Name));
            }
            return emailAddresses;
        }
    }
}
