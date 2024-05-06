using SendGrid;
using TStuff.Model.Emails;

namespace TStuff.Logic.Services.Abstractions
{
    public interface IEmailService
    {
        Task<Response> SendEmailAsync(string toEmail, string toName, string subject, string message);

        Task<Response> SendTemplatedEmailAsync<T>(T emailParameters) where T : BaseEmail;
    }
}
