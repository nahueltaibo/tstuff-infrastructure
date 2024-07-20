using TStuff.Model;
using TStuff.Model.Emails;

namespace TStuff.Logic.Services.Abstractions
{
    public interface IEmailService
    {
        Task SendEmailAsync(Email email);
        Task SendNoReplyEmailAsync(Email email);
        Task SendTemplatedEmailAsync<M>(Email email, string templateName, M model) where M : TemplateModel;

        Task SendTemplatedNoReplyEmailAsync<M>(Email email, string templateName, M model) where M : TemplateModel;
    }
}
