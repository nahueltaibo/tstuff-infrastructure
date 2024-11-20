using Microsoft.Extensions.Options;
using SendGrid.Helpers.Mail;
using TStuff.Notifications.Configuration;
using TStuff.Notifications.Models;

namespace TStuff.Notifications.Email.Providers.SendGrid
{
    public class SendGridEmailService : IEmailService
    {
        private readonly SendGridOptions _sendGridSettings;
        private readonly ISendGridClient _sendgridClient;
        private readonly EmailOptions _options;

        public SendGridEmailService(
            IOptions<EmailOptions> options, 
            IOptions<SendGridOptions> sendGridSettings,
            ISendGridClient sendgridClient)
        {
            _sendGridSettings = sendGridSettings.Value;
            _sendgridClient = sendgridClient;
            _options = options.Value;
        }

        public async Task SendAsync(Models.Email email)
        {
            var msg = BuildSendgridEmailMessage(email);

            // Add audit email if configured
            if (!string.IsNullOrEmpty(_sendGridSettings.AuditEmail))
            {
                msg.AddBcc(new EmailAddress(_sendGridSettings.AuditEmail));
            }

            await SendEmailMessageAsync(msg);
        }

        public async Task SendNoReplyEmailAsync(Models.Email email)
        {
            email.From = new MailBox
            {
                Name = _options.NoReplyName,
                Email = _options.NoReplyEmail
            };

            await SendAsync(email);
        }

        public async Task SendTemplatedEmailAsync<M>(Models.Email email, string templateName, M model)
        {
            email.IsHtml = true;
            var msg = BuildSendgridEmailMessage(email);

            msg.TemplateId = templateName;
            msg.SetTemplateData(model);

            await SendEmailMessageAsync(msg);
        }

        public async Task SendTemplatedNoReplyEmailAsync<M>(Models.Email email, string templateName, M model)
        {
            email.From = new MailBox
            {
                Name = _options.NoReplyName,
                Email = _options.NoReplyEmail
            };

            await SendTemplatedEmailAsync(email, templateName, model);
        }

        private async Task SendEmailMessageAsync(SendGridMessage msg)
        {
            var response = await _sendgridClient.SendEmailAsync(msg);

            if (!response.IsSuccessStatusCode)
            {
                var errorBody = response.Body != null ? await response.Body.ReadAsStringAsync() : "No error details available";
                throw new Exception($"Failed to send email. Status code: {response.StatusCode}. Body: {errorBody}");
            }
        }

        private SendGridMessage BuildSendgridEmailMessage(Models.Email email)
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
    }
}