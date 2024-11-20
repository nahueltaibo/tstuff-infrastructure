using TStuff.Model;
using TStuff.Notifications.Models;
using TStuff.Notifications.Core;

namespace TStuff.Notifications.Email
{
    public interface IEmailService : INotificationService<Models.Email>
    {
        Task SendNoReplyEmailAsync(Models.Email email);
        Task SendTemplatedEmailAsync<M>(Models.Email email, string templateName, M model) where M : TemplateModel;
        Task SendTemplatedNoReplyEmailAsync<M>(Models.Email email, string templateName, M model) where M : TemplateModel;
    }
} 