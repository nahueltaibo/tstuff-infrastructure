using System.Reflection;

namespace TStuff.Notifications.Email
{
    /// <summary>
    /// Renders email templates with strongly-typed models
    /// </summary>
    public interface IEmailTemplateRenderer
    {
        /// <summary>
        /// Render a template from the specified assembly with a model
        /// </summary>
        /// <typeparam name="TModel">Strongly-typed template model</typeparam>
        /// <param name="templateName">Template name (e.g., "PriceAlert" for PriceAlert.cshtml)</param>
        /// <param name="model">Data to render with template</param>
        /// <param name="templateAssembly">Assembly containing embedded template resources</param>
        /// <returns>Rendered HTML string</returns>
        Task<string> RenderAsync<TModel>(string templateName, TModel model, Assembly templateAssembly);
    }
}
