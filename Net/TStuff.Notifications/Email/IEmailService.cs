using TStuff.Model;
using TStuff.Notifications.Core;

namespace TStuff.Notifications.Email
{
    public interface IEmailService
    {
        Task SendAsync(Models.Email email);
        Task SendNoReplyEmailAsync(Models.Email email);
        Task SendTemplatedEmailAsync<M>(Models.Email email, string templateName, M model);
        Task SendTemplatedNoReplyEmailAsync<M>(Models.Email email, string templateName, M model);
    }
} 