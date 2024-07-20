using TStuff.Model.Emails;

namespace TStuff.Logic.Services.Abstractions
{
    public interface IEmailSender
    {
        Task SendEmailAsync(Email email);
    }
}
