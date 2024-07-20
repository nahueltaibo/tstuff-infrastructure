using Microsoft.CodeAnalysis;
using Microsoft.Extensions.Options;
using SendGrid;
using SendGrid.Helpers.Mail;
using TStuff.Logic.Services.Abstractions;
using TStuff.Model;
using TStuff.Model.Configuration;
using TStuff.Model.Emails;

namespace TStuff.Logic.Services
{
    public class SendgridEmailService : IEmailService
    {
        private readonly SendGridOptions sendGridSettings;
        private readonly SendGridClient sendgridClient;
        private readonly EmailOptions options;

        public SendgridEmailService(IOptions<EmailOptions> options, IOptions<SendGridOptions> sendGridSettings)
        {
            this.sendGridSettings = sendGridSettings.Value;
            sendgridClient = new SendGridClient(this.sendGridSettings.ApiKey);
            this.options = options.Value;
        }

        public async Task SendNoReplyEmailAsync(Email email)
        {
            email.From = new MailBox
            {
                Name = options.NoReplyName,
                Email = options.NoReplyEmail
            };

            await this.SendEmailAsync(email);
        }

        public async Task SendEmailAsync(Email email)
        {
            var client = new SendGridClient(sendGridSettings.ApiKey);

            SendGridMessage msg = BuildSendgridEmailMessage(email);

            var response = await client.SendEmailAsync(msg);

            if (!response.IsSuccessStatusCode)
            {
                throw new Exception($"Failed to send email. Status code: {response.StatusCode}. Body: {response.Body}");
            }
        }

        public async Task SendTemplatedNoReplyEmailAsync<M>(Email email, string templateName, M model) where M : TemplateModel
        {
            email.From = new MailBox
            {
                Name = options.NoReplyName,
                Email = options.NoReplyEmail
            };

            await this.SendTemplatedEmailAsync(email, templateName, model);
        }

        public async Task SendTemplatedEmailAsync<M>(Email email, string templateName, M model) where M : TemplateModel
        {
            // Template emails are HTML
            email.IsHtml = true;

            var client = new SendGridClient(sendGridSettings.ApiKey);

            SendGridMessage msg = BuildSendgridEmailMessage(email);

            msg.TemplateId = templateName;
            msg.SetTemplateData(model);

            var response = await client.SendEmailAsync(msg);

            if (!response.IsSuccessStatusCode)
            {
                throw new Exception($"Failed to send email. Status code: {response.StatusCode}. Body: {await response.Body.ReadAsStringAsync()}");
            }
        }

        private SendGridMessage BuildSendgridEmailMessage(Email email)
        {
            var msg = new SendGridMessage
            {
                From = new EmailAddress(email.From.Email, email.From.Name),
                Subject = email.Subject,
                Personalizations = new List<Personalization>
                {
                    new Personalization
                    {
                        Tos = ToSendgridEmailAddressList(email.To),
                        Ccs = ToSendgridEmailAddressList(email.Cc),
                        Bccs = ToSendgridEmailAddressList(email.Bcc)
                    }
                }
            };

            if (email.IsHtml)
            {
                msg.HtmlContent = email.Body;
            }
            else
            {
                msg.PlainTextContent = email.Body;
            }

            return msg;
        }

        private List<EmailAddress> ToSendgridEmailAddressList(IList<MailBox> mailboxes)
        {
            if (mailboxes == null)
            {
                return null;
            }
            return mailboxes.Select(x => new EmailAddress(x.Email, x.Name)).ToList();
        }

        private void CompleteEmailParameters<T>(T emailParameters) where T : BaseEmail
        {
            emailParameters.Sender_Email = emailParameters.Sender_Email ?? sendGridSettings.FromEmail;
            emailParameters.Sender_Name = emailParameters.Sender_Name ?? sendGridSettings.FromName;
            emailParameters.Sender_Address = emailParameters.Sender_Address ?? sendGridSettings.FromAddress;
            emailParameters.Sender_City = emailParameters.Sender_City ?? sendGridSettings.FromCity;
            emailParameters.Sender_ZipCode = emailParameters.Sender_ZipCode ?? sendGridSettings.FromZipCode;
            emailParameters.Sender_State = emailParameters.Sender_State ?? sendGridSettings.FromState;
        }
    }
}
