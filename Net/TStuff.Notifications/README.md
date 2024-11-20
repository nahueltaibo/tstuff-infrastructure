# TStuff.Notifications

A flexible notification system for TStuff applications, currently supporting email notifications with multiple providers (SendGrid, SMTP).

## Configuration

Add the following sections to your `appsettings.json`:

```json
{
  "Email": {
    "NoReplyEmail": "noreply@yourdomain.com",
    "NoReplyName": "No Reply",
    "AuditEmail": "audit@yourdomain.com"
  },
  "SendGrid": {
    "ApiKey": "your-sendgrid-api-key",
    "AuditEmail": "audit@yourdomain.com"
  },
  "Smtp": {
    "Host": "smtp.yourdomain.com",
    "Port": 587,
    "Username": "your-username",
    "Password": "your-password",
    "Ssl": true,
    "AuditEmail": "audit@yourdomain.com"
  }
}
```

## Usage

### 1. Register Services

In your `Program.cs` or startup configuration, you have several options:

```csharp
// Option 1: Use default provider (SendGrid)
builder.Services.AddTStuffNotifications(builder.Configuration);

// Option 2: Explicitly specify the provider
builder.Services.AddTStuffNotifications(builder.Configuration, NotificationProvider.Smtp);

// Option 3: Use fluent methods
builder.Services.AddTStuffNotificationsWithSendGrid(builder.Configuration);
// or
builder.Services.AddTStuffNotificationsWithSmtp(builder.Configuration);
```

This will automatically:
1. Register all required configurations from appsettings.json
2. Register the appropriate email service and sender implementations
3. Set up dependency injection for IEmailService and IEmailSender

### 2. Basic Email Usage

```csharp
using TStuff.Notifications.Models;

public class YourService
{
    private readonly IEmailService _emailService;

    public YourService(IEmailService emailService)
    {
        _emailService = emailService;
    }

    public async Task SendWelcomeEmail(string userEmail, string userName)
    {
        var email = new Email
        {
            To = new List<MailBox> 
            { 
                new MailBox 
                { 
                    Email = userEmail, 
                    Name = userName 
                } 
            },
            Subject = "Welcome!",
            Body = "Welcome to our platform!",
            IsHtml = true
        };

        await _emailService.SendNoReplyEmailAsync(email);
    }
}
```

### 3. Templated Email Usage

```csharp
public class WelcomeTemplate : TemplateModel
{
    public string UserName { get; set; }
    public string ActivationLink { get; set; }
}

public async Task SendTemplatedWelcomeEmail(string userEmail, string userName, string activationLink)
{
    var email = new Email
    {
        To = new List<MailBox> { new MailBox { Email = userEmail, Name = userName } }
    };

    var model = new WelcomeTemplate
    {
        UserName = userName,
        ActivationLink = activationLink
    };

    await _emailService.SendTemplatedNoReplyEmailAsync(
        email,
        "d-your-sendgrid-template-id",
        model
    );
}
```

## Architecture

The package follows a provider-based architecture:

- `INotificationService<T>`: Base interface for all notification services
- `INotificationSender<T>`: Base interface for all notification senders
- `IEmailService`: Email-specific notification service
- `IEmailSender`: Email-specific notification sender

### Providers

Currently supported email providers:
- SendGrid
- SMTP

## Adding New Notification Types

To add a new notification type:

1. Create your notification model
2. Implement `INotificationService<T>` and `INotificationSender<T>`
3. Create your provider implementation

Example for SMS:

```csharp
public class SmsMessage
{
    public string To { get; set; }
    public string Message { get; set; }
}

public interface ISmsService : INotificationService<SmsMessage> { }
public interface ISmsSender : INotificationSender<SmsMessage> { }

public class TwilioSmsSender : ISmsSender
{
    public async Task SendAsync(SmsMessage notification)
    {
        // Implementation
    }
}
```

## Contributing

Contributions are welcome! Please feel free to submit a Pull Request.

## License

This project is licensed under the MIT License - see the LICENSE file for details. 