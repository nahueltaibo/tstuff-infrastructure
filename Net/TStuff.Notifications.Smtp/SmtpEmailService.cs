using System.Reflection;
using Microsoft.Extensions.Options;
using TStuff.Notifications.Configuration;
using TStuff.Notifications.Email;

namespace TStuff.Notifications.Smtp
{
    public class SmtpEmailService : IEmailService
    {
        private readonly IEmailSender _emailSender;
        private readonly IEmailTemplateRenderer? _templateRenderer;
        private readonly EmailOptions _emailOptions;

        public SmtpEmailService(
            IEmailSender emailSender,
            IOptions<EmailOptions> emailOptions,
            IEmailTemplateRenderer? templateRenderer = null)
        {
            _emailSender = emailSender ?? throw new ArgumentNullException(nameof(emailSender));
            _emailOptions = emailOptions.Value ?? throw new ArgumentNullException(nameof(emailOptions));
            _templateRenderer = templateRenderer;
        }

        public async Task SendAsync(Models.Email email)
        {
            if (email == null)
                throw new ArgumentNullException(nameof(email));

            await _emailSender.SendAsync(email);
        }

        public async Task SendNoReplyEmailAsync(Models.Email email)
        {
            if (email == null)
                throw new ArgumentNullException(nameof(email));

            // Set From to no-reply address
            email.From = new Models.MailBox
            {
                Email = _emailOptions.NoReplyEmail,
                Name = _emailOptions.NoReplyName
            };

            await _emailSender.SendAsync(email);
        }

        public async Task SendTemplatedEmailAsync<TModel>(
            Models.Email email, 
            string templateName, 
            TModel model, 
            Assembly templateAssembly)
        {
            if (_templateRenderer == null)
                throw new InvalidOperationException(
                    "Template rendering is not configured. Please register IEmailTemplateRenderer.");

            if (email == null)
                throw new ArgumentNullException(nameof(email));

            if (string.IsNullOrWhiteSpace(templateName))
                throw new ArgumentException("Template name is required", nameof(templateName));

            if (templateAssembly == null)
                throw new ArgumentNullException(nameof(templateAssembly));

            // Render template
            var html = await _templateRenderer.RenderAsync(templateName, model, templateAssembly);

            // Set body as HTML
            email.Body = html;
            email.IsHtml = true;

            // Send email
            await _emailSender.SendAsync(email);
        }

        public async Task SendTemplatedNoReplyEmailAsync<TModel>(
            Models.Email email, 
            string templateName, 
            TModel model, 
            Assembly templateAssembly)
        {
            if (email == null)
                throw new ArgumentNullException(nameof(email));

            // Set From to no-reply address
            email.From = new Models.MailBox
            {
                Email = _emailOptions.NoReplyEmail,
                Name = _emailOptions.NoReplyName
            };

            await SendTemplatedEmailAsync(email, templateName, model, templateAssembly);
        }
    }
}
