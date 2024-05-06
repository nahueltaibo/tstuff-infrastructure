using Microsoft.Extensions.Options;
using SendGrid;
using SendGrid.Helpers.Mail;
using TStuff.Logic.Services.Abstractions;
using TStuff.Model.Configuration;
using TStuff.Model.Emails;

namespace TStuff.Logic.Services
{
    public class EmailService : IEmailService
    {
        private readonly SendGridSettings sendGridSettings;
        private readonly SendGridClient sendgridClient;

        public EmailService(IOptions<SendGridSettings> sendGridSettings)
        {
            this.sendGridSettings = sendGridSettings.Value;
            sendgridClient = new SendGridClient(this.sendGridSettings.ApiKey);
        }

        public async Task<Response> SendTemplatedEmailAsync<T>(T emailParameters) where T : BaseEmail
        {
            var from = new EmailAddress(sendGridSettings.FromEmail, sendGridSettings.FromName);
            var to = new EmailAddress(emailParameters.To_Email, emailParameters.To_Name);

            this.CompleteEmailParameters(emailParameters);

            var msg = MailHelper.CreateSingleTemplateEmail(from, to, emailParameters.TemplateId, emailParameters);

            var response = await sendgridClient.SendEmailAsync(msg);

            return response;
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

        public async Task<Response> SendEmailAsync(string toEmail, string toName, string subject, string message)
        {
            var client = new SendGridClient(sendGridSettings.ApiKey);
            var from = new EmailAddress(sendGridSettings.FromEmail, sendGridSettings.FromName);
            var to = new EmailAddress(toEmail, toName);

            var msg = MailHelper.CreateSingleEmail(from, to, subject, message, message);

            var response = await client.SendEmailAsync(msg);

            return response;
        }
    }
}
