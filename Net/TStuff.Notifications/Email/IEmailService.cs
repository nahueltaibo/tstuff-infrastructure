using System.Reflection;
using TStuff.Notifications.Core;

namespace TStuff.Notifications.Email
{
    public interface IEmailService : INotificationService<Models.Email>
    {
        /// <summary>
        /// Send a plain email with a custom From address
        /// </summary>
        new Task SendAsync(Models.Email email);

        /// <summary>
        /// Send a plain email from the no-reply address
        /// </summary>
        Task SendNoReplyEmailAsync(Models.Email email);

        /// <summary>
        /// Send a templated email with a custom From address
        /// </summary>
        /// <typeparam name="TModel">Strongly-typed template model</typeparam>
        /// <param name="email">Email details (To, Subject, etc.)</param>
        /// <param name="templateName">Template name</param>
        /// <param name="model">Data to render with template</param>
        /// <param name="templateAssembly">Assembly containing embedded templates</param>
        Task SendTemplatedEmailAsync<TModel>(Models.Email email, string templateName, TModel model, Assembly templateAssembly);

        /// <summary>
        /// Send a templated email from the no-reply address
        /// </summary>
        /// <typeparam name="TModel">Strongly-typed template model</typeparam>
        /// <param name="email">Email details (To, Subject, etc.)</param>
        /// <param name="templateName">Template name</param>
        /// <param name="model">Data to render with template</param>
        /// <param name="templateAssembly">Assembly containing embedded templates</param>
        Task SendTemplatedNoReplyEmailAsync<TModel>(Models.Email email, string templateName, TModel model, Assembly templateAssembly);
    }
} 
