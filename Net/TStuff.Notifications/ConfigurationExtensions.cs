using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TStuff.Notifications.Configuration;
using TStuff.Notifications.Email;

namespace TStuff.Notifications
{
    public static class ConfigurationExtensions
    {
        private const string DOCUMENTATION_URL = "https://github.com/nahueltaibo/tstuff-infrastucture/tree/main/Net/TStuff.Notifications";

        public static IServiceCollection AddTStuffNotifications(
            this IServiceCollection services,
            IConfiguration configuration,
            NotificationProvider provider = NotificationProvider.Smtp)
        {
            // Validate common email configuration
            var emailSection = configuration.GetSection("Email");
            if (!emailSection.Exists())
            {
                throw new InvalidOperationException(
                    $"Missing 'Email' configuration section. Please refer to the documentation at {DOCUMENTATION_URL} " +
                    "for setup instructions and configuration examples.");
            }

            services.Configure<EmailOptions>(emailSection);

            switch (provider)
            {
                case NotificationProvider.Smtp:
                    ConfigureSmtp(services, configuration);
                    break;

                default:
                    throw new ArgumentException(
                        $"Unsupported provider: {provider}. See supported providers at {DOCUMENTATION_URL}", 
                        nameof(provider));
            }

            return services;
        }

        private static void ConfigureSmtp(IServiceCollection services, IConfiguration configuration)
        {
            var smtpSection = configuration.GetSection("Smtp");
            if (!smtpSection.Exists())
            {
                throw new InvalidOperationException(
                    $"Missing 'Smtp' configuration section. Please refer to the documentation at {DOCUMENTATION_URL} " +
                    "for SMTP setup instructions and configuration examples.");
            }

            var options = smtpSection.Get<SmtpOptions>();
            if (string.IsNullOrWhiteSpace(options?.Host))
            {
                throw new InvalidOperationException(
                    $"SMTP Host is required but was not found in configuration. " +
                    $"See configuration examples at {DOCUMENTATION_URL}");
            }

            if (options.Port <= 0)
            {
                throw new InvalidOperationException(
                    $"SMTP Port must be greater than 0. " +
                    $"See configuration examples at {DOCUMENTATION_URL}");
            }

            //services.Configure<SmtpOptions>(smtpSection);
            //services.AddScoped<IEmailService, SmtpEmailService>();
            //services.AddScoped<IEmailSender, SmtpEmailSender>();
        }

        public static IServiceCollection AddTStuffNotificationsWithSmtp(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            return AddTStuffNotifications(services, configuration, NotificationProvider.Smtp);
        }
    }

    public enum NotificationProvider
    {
        Smtp
    }
} 
