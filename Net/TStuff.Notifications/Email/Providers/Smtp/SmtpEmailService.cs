using Microsoft.Extensions.Options;
using TStuff.Model;
using TStuff.Notifications.Configuration;
using TStuff.Notifications.Models;

namespace TStuff.Notifications.Email.Providers.Smtp
{
    public class SmtpEmailService : IEmailService
    {
        private readonly EmailOptions emailOptions;
        private readonly IEmailSender emailSender;

        public SmtpEmailService(
            IOptions<EmailOptions> emailOptions,
            IEmailSender emailSender)
        {
            this.emailOptions = emailOptions.Value;
            this.emailSender = emailSender;
        }

        public async Task SendAsync(Models.Email email)
        {
            await emailSender.SendAsync(email);
        }

        public async Task SendNoReplyEmailAsync(Models.Email email)
        {
            email.From = new MailBox
            {
                Name = emailOptions.NoReplyName,
                Email = emailOptions.NoReplyEmail
            };

            await SendAsync(email);
        }

        public async Task SendTemplatedEmailAsync<M>(Models.Email email, string templateName, M model) where M : TemplateModel
        {
            // SMTP doesn't support templating directly
            // You might want to use a template engine like RazorLight here
            throw new NotImplementedException("SMTP provider does not support templated emails directly.");
        }

        public async Task SendTemplatedNoReplyEmailAsync<M>(Models.Email email, string templateName, M model) where M : TemplateModel
        {
            email.From = new MailBox
            {
                Name = emailOptions.NoReplyName,
                Email = emailOptions.NoReplyEmail
            };

            await SendTemplatedEmailAsync(email, templateName, model);
        }
    }
} 