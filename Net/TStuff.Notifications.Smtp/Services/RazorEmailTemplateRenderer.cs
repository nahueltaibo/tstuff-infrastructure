using System.Reflection;
using RazorLight;
using TStuff.Notifications.Email;

namespace TStuff.Notifications.Smtp.Services
{
    public class RazorEmailTemplateRenderer : IEmailTemplateRenderer
    {
        private readonly Dictionary<string, IRazorLightEngine> _engineCache = new();
        private readonly object _lock = new();

        public async Task<string> RenderAsync<TModel>(
            string templateName, 
            TModel model, 
            Assembly templateAssembly)
        {
            if (string.IsNullOrWhiteSpace(templateName))
                throw new ArgumentException("Template name is required", nameof(templateName));

            if (templateAssembly == null)
                throw new ArgumentNullException(nameof(templateAssembly));

            var engine = GetOrCreateEngine(templateAssembly);

            try
            {
                var result = await engine.CompileRenderAsync(templateName, model);
                return result;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    $"Failed to render template '{templateName}' from assembly '{templateAssembly.GetName().Name}'", 
                    ex);
            }
        }

        private IRazorLightEngine GetOrCreateEngine(Assembly templateAssembly)
        {
            var assemblyKey = templateAssembly.GetName().Name ?? templateAssembly.FullName ?? string.Empty;

            lock (_lock)
            {
                if (!_engineCache.ContainsKey(assemblyKey))
                {
                    var engine = new RazorLightEngineBuilder()
                        .UseEmbeddedResourcesProject(templateAssembly)
                        .UseMemoryCachingProvider()
                        .Build();

                    _engineCache[assemblyKey] = engine;
                }

                return _engineCache[assemblyKey];
            }
        }
    }
}
