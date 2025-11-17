using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TStuff.Notifications.Configuration;
using TStuff.Notifications.Email;
using TStuff.Notifications.Smtp.Configuration;
using TStuff.Notifications.Smtp.Services;

namespace TStuff.Notifications.Smtp
{
    public static class ServiceCollectionExtensions
    {
        /// <summary>
        /// Add TStuff.Notifications framework with SMTP provider
        /// </summary>
        /// <param name="services">Service collection</param>
        /// <param name="configuration">Configuration containing Email and Smtp sections</param>
        /// <returns>Service collection for chaining</returns>
        public static IServiceCollection AddTStuffNotificationsWithSmtp(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            // Configure options
            services.Configure<EmailOptions>(configuration.GetSection("Email"));
            services.Configure<SmtpOptions>(configuration.GetSection("Smtp"));

            // Register services
            services.AddScoped<IEmailSender, SmtpEmailSender>();
            services.AddScoped<IEmailTemplateRenderer, RazorEmailTemplateRenderer>();
            services.AddScoped<IEmailService, SmtpEmailService>();

            return services;
        }

        /// <summary>
        /// Add TStuff.Notifications framework with SMTP provider (manual configuration)
        /// </summary>
        /// <param name="services">Service collection</param>
        /// <param name="emailOptions">Email configuration action</param>
        /// <param name="smtpOptions">SMTP configuration action</param>
        /// <returns>Service collection for chaining</returns>
        public static IServiceCollection AddTStuffNotificationsWithSmtp(
            this IServiceCollection services,
            Action<EmailOptions> emailOptions,
            Action<SmtpOptions> smtpOptions)
        {
            // Configure options
            services.Configure(emailOptions);
            services.Configure(smtpOptions);

            // Register services
            services.AddScoped<IEmailSender, SmtpEmailSender>();
            services.AddScoped<IEmailTemplateRenderer, RazorEmailTemplateRenderer>();
            services.AddScoped<IEmailService, SmtpEmailService>();

            return services;
        }
    }
}
