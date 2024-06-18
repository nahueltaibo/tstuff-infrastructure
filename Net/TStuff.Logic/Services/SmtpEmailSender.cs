using System.Net.Mail;
using TStuff.Logic.Services.Abstractions;

namespace TStuff.Logic.Services
{
    public class SmtpEmailSender : IEmailSender
    {
        private readonly SmtpClient smtpClient;

        public SmtpEmailSender(SmtpClient smtpClient)
        {
            this.smtpClient = smtpClient;
        }

        public async Task SendEmailAsync(MailMessage mailMessage)
        {
            await smtpClient.SendMailAsync(mailMessage);
        }
    }
}
