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

            // Note: Actual SMTP implementation registration is done via AddTStuffNotificationsWithSmtp()
            // in TStuff.Notifications.Smtp package. This method only validates configuration exists.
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
