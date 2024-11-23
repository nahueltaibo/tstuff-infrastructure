using Microsoft.Extensions.Options;
using TStuff.Model;
using TStuff.Notifications.Configuration;
using TStuff.Notifications.Models;

namespace TStuff.Notifications.Email.Providers.Smtp
{
    public class SmtpEmailService : IEmailService
    {
        private readonly EmailOptions _emailOptions;
        private readonly ISmtpClient _smtpClient;

        public SmtpEmailService(
            IOptions<EmailOptions> emailOptions,
            IOptions<SmtpOptions> smtpOptions,
            ISmtpClient smtpClient)
        {
            _emailOptions = emailOptions.Value;
            _smtpClient = smtpClient;
        }

        public async Task SendAsync(Models.Email email)
        {
            var message = BuildSmtpMessage(email);
            await SendEmailMessageAsync(message);
        }

        public async Task SendNoReplyEmailAsync(Models.Email email)
        {
            email.From = new MailBox
            {
                Name = _emailOptions.NoReplyName,
                Email = _emailOptions.NoReplyEmail
            };

            await SendAsync(email);
        }

        public async Task SendTemplatedEmailAsync<M>(Models.Email email, string templateName, M model)
        {
            // SMTP doesn't support templating directly
            // You might want to use a template engine like RazorLight here
            throw new NotImplementedException("SMTP provider does not support templated emails directly.");
        }

        public async Task SendTemplatedNoReplyEmailAsync<M>(Models.Email email, string templateName, M model)
        {
            email.From = new MailBox
            {
                Name = _emailOptions.NoReplyName,
                Email = _emailOptions.NoReplyEmail
            };

            await SendTemplatedEmailAsync(email, templateName, model);
        }

        private async Task SendEmailMessageAsync(SmtpMessage message)
        {
            var response = await _smtpClient.SendAsync(message);

            if (!response.IsSuccess)
            {
                throw new Exception($"Failed to send email. Error: {response.ErrorMessage}");
            }
        }

        private SmtpMessage BuildSmtpMessage(Models.Email email)
        {
            var message = new SmtpMessage
            {
                From = new SmtpMailAddress(email.From.Email, email.From.Name),
                Subject = email.Subject,
                Body = email.Body,
                IsBodyHtml = email.IsHtml
            };

            message.To.AddRange(ToSmtpAddressList(email.To));

            if (email.Cc != null)
            {
                message.Cc.AddRange(ToSmtpAddressList(email.Cc));
            }

            if (email.Bcc != null)
            {
                message.Bcc.AddRange(ToSmtpAddressList(email.Bcc));
            }

            return message;
        }

        private List<SmtpMailAddress> ToSmtpAddressList(IList<MailBox> mailboxes)
        {
            if (mailboxes == null)
            {
                return new List<SmtpMailAddress>();
            }
            return mailboxes.Select(x => new SmtpMailAddress(x.Email, x.Name)).ToList();
        }
    }
}