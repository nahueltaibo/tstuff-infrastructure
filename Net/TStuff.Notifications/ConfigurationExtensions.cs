using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TStuff.Notifications.Configuration;
using TStuff.Notifications.Email;
using TStuff.Notifications.Email.Providers.SendGrid;
using TStuff.Notifications.Email.Providers.Smtp;

namespace TStuff.Notifications
{
    public static class ConfigurationExtensions
    {
        public static IServiceCollection AddTStuffNotifications(
            this IServiceCollection services,
            IConfiguration configuration,
            NotificationProvider provider = NotificationProvider.SendGrid)
        {
            // Register common configurations
            services.Configure<EmailOptions>(configuration.GetSection("Email"));

            switch (provider)
            {
                case NotificationProvider.SendGrid:
                    services.Configure<SendGridOptions>(configuration.GetSection("SendGrid"));
                    services.AddScoped<IEmailService, SendGridEmailService>();
                    services.AddScoped<IEmailSender, SendGridEmailSender>();
                    break;

                case NotificationProvider.Smtp:
                    services.Configure<SmtpOptions>(configuration.GetSection("Smtp"));
                    services.AddScoped<IEmailService, SmtpEmailService>();
                    services.AddScoped<IEmailSender, SmtpEmailSender>();
                    break;

                default:
                    throw new ArgumentException($"Unsupported provider: {provider}", nameof(provider));
            }

            return services;
        }

        // Fluent methods for more specific configurations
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