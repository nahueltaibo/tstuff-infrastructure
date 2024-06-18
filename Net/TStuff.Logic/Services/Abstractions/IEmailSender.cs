using System.Net.Mail;

namespace TStuff.Logic.Services.Abstractions
{
    public interface IEmailSender
    {
        Task SendEmailAsync(MailMessage mailMessage);
    }
}
