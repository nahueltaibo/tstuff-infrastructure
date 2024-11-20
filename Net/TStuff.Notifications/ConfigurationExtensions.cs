using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TStuff.Notifications.Configuration;
using TStuff.Notifications.Email;
using TStuff.Notifications.Email.Providers.SendGrid;
using TStuff.Notifications.Email.Providers.Smtp;

namespace TStuff.Notifications
{
    public static class ConfigurationExtensions
    {
        private const string DOCUMENTATION_URL = "https://github.com/nahueltaibo/tstuff-infrastucture/tree/main/Net/TStuff.Notifications";

        public static IServiceCollection AddTStuffNotifications(
            this IServiceCollection services,
            IConfiguration configuration,
            NotificationProvider provider = NotificationProvider.SendGrid)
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
                case NotificationProvider.SendGrid:
                    ConfigureSendGrid(services, configuration);
                    break;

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

        private static void ConfigureSendGrid(IServiceCollection services, IConfiguration configuration)
        {
            var sendGridSection = configuration.GetSection("SendGrid");
            if (!sendGridSection.Exists())
            {
                throw new InvalidOperationException(
                    $"Missing 'SendGrid' configuration section. Please refer to the documentation at {DOCUMENTATION_URL} " +
                    "for SendGrid setup instructions and configuration examples.");
            }

            var options = sendGridSection.Get<SendGridOptions>();
            if (string.IsNullOrWhiteSpace(options?.ApiKey))
            {
                throw new InvalidOperationException(
                    $"SendGrid ApiKey is required but was not found in configuration. " +
                    $"See configuration examples at {DOCUMENTATION_URL}");
            }

            services.Configure<SendGridOptions>(sendGridSection);
            
            // Register SendGrid client
            services.AddScoped<ISendGridClient>(sp => 
                new SendGridClientAdapter(sp.GetRequiredService<IOptions<SendGridOptions>>().Value.ApiKey));
            
            // Register email service
            services.AddScoped<IEmailService, SendGridEmailService>();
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

            services.Configure<SmtpOptions>(smtpSection);
            
            // Register SMTP client
            services.AddScoped<ISmtpClient, SmtpClientAdapter>();
            
            // Register email service
            services.AddScoped<IEmailService, SmtpEmailService>();
        }

        public static IServiceCollection AddTStuffNotificationsWithSendGrid(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            return AddTStuffNotifications(services, configuration, NotificationProvider.SendGrid);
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
        SendGrid,
        Smtp
    }
} 