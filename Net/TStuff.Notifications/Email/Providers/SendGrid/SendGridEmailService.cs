using Microsoft.Extensions.Options;
using SendGrid;
using SendGrid.Helpers.Mail;
using TStuff.Domain;
using TStuff.Notifications.Configuration;
using TStuff.Notifications.Models;

namespace TStuff.Notifications.Email.Providers.SendGrid
{
    public class SendGridEmailService : IEmailService
    {
        private readonly SendGridOptions sendGridSettings;
        private readonly SendGridClient sendgridClient;
        private readonly EmailOptions options;

        public SendGridEmailService(IOptions<EmailOptions> options, IOptions<SendGridOptions> sendGridSettings)
        {
            this.sendGridSettings = sendGridSettings.Value;
            sendgridClient = new SendGridClient(this.sendGridSettings.ApiKey);
            this.options = options.Value;
        }

        public async Task SendAsync(Models.Email email)
        {
            await SendEmailAsync(email);
        }

        public async Task SendNoReplyEmailAsync(Models.Email email)
        {
            email.From = new MailBox
            {
                Name = options.NoReplyName,
                Email = options.NoReplyEmail
            };

            await SendEmailAsync(email);
        }

        private async Task SendEmailAsync(Models.Email email)
        {
            var client = new SendGridClient(sendGridSettings.ApiKey);
            SendGridMessage msg = BuildSendgridEmailMessage(email);
            var response = await client.SendEmailAsync(msg);

            if (!response.IsSuccessStatusCode)
            {
                throw new Exception($"Failed to send email. Status code: {response.StatusCode}. Body: {response.Body}");
            }
        }

        //public async Task SendTemplatedNoReplyEmailAsync<M>(Models.Email email, string templateName, M model) where M : TemplateModel
        //{
        //    email.From = new MailBox
        //    {
        //        Name = options.NoReplyName,
        //        Email = options.NoReplyEmail
        //    };

        //    await SendTemplatedEmailAsync(email, templateName, model);
        //}

        //public async Task SendTemplatedEmailAsync<M>(Models.Email email, string templateName, M model) where M : TemplateModel
        //{
        //    email.IsHtml = true;
        //    var client = new SendGridClient(sendGridSettings.ApiKey);
        //    SendGridMessage msg = BuildSendgridEmailMessage(email);

        //    msg.TemplateId = templateName;
        //    msg.SetTemplateData(model);

        //    var response = await client.SendEmailAsync(msg);

        //    if (!response.IsSuccessStatusCode)
        //    {
        //        throw new Exception($"Failed to send email. Status code: {response.StatusCode}. Body: {await response.Body.ReadAsStringAsync()}");
        //    }
        //}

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
