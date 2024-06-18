using RazorLight;
using System.Net.Mail;
using Microsoft.Extensions.Options;
using TStuff.Model.Configuration;
using TStuff.Logic.Services.Abstractions;

namespace TStuff.Logic.Services
{
    public class RazorEmailService : IRazorEmailService
    {
        private readonly IRazorLightEngine engine;
        private readonly IEmailSender emailSender;
        private readonly RazorEmailOptions options;

        public RazorEmailService(IRazorLightEngine engine, IEmailSender emailSender, IOptions<RazorEmailOptions> options)
        {
            this.options = options.Value;

            //_razorLightEngine = new RazorLightEngineBuilder()
            //    .UseEmbeddedResourcesProject(typeof(RazorEmailService))
            //    .UseMemoryCachingProvider()
            //    .Build();
            this.engine = engine;
            this.emailSender = emailSender;
        }
        public async Task SendEmailAsync(string fromEmail, string toEmail, string subject, string htmlContent)
        {
            var mailMessage = new MailMessage
            {
                From = new MailAddress(fromEmail),
                Subject = subject,
                Body = htmlContent,
                IsBodyHtml = true,
            };
            mailMessage.To.Add(toEmail);

            await emailSender.SendEmailAsync(mailMessage);
        }

        public async Task SendTemplatedEmailAsync<T>(string fromEmail, string toEmail, string subject, string template, T model)
        {
            string htmlContent = await GenerateEmailContent(template, model);
            await SendEmailAsync(fromEmail, toEmail, subject, htmlContent);
        }

        public async Task<string> GenerateEmailContent<T>(string template, T model)
        {
            return await engine.CompileRenderAsync(template, model);
        }
    }
}
