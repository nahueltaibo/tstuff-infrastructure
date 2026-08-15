# Notifications

Two projects: `TStuff.Notifications` holds provider-agnostic contracts, `TStuff.Notifications.Smtp` is the only implementation.

## Contracts

```csharp
INotificationService<T> / INotificationSender<T>   // generic base
IEmailService : INotificationService<Email>        // + no-reply and templated overloads
IEmailSender  : INotificationSender<Email>
IEmailTemplateRenderer                             // RenderAsync<TModel>(name, model, assembly)
```

`Email` carries `From`, `To`, `Cc`, `Bcc` (all `MailBox { Name, Email }`), `Subject`, `Body`, `IsHtml`.

## SMTP provider

`TStuff.Notifications.Smtp` uses MailKit/MimeKit for transport and RazorLight for templates.

```csharp
builder.Services.AddTStuffNotificationsWithSmtp(builder.Configuration);
// or, without configuration binding:
builder.Services.AddTStuffNotificationsWithSmtp(
    email => { email.NoReplyEmail = "..."; },
    smtp  => { smtp.Host = "..."; });
```

Registers `IEmailSender` → `SmtpEmailSender`, `IEmailTemplateRenderer` → `RazorEmailTemplateRenderer`, `IEmailService` → `SmtpEmailService`, all scoped.

## Configuration

```json
{
  "Email": {
    "NoReplyEmail": "noreply@yourdomain.com",
    "NoReplyName": "No Reply",
    "AuditEmail": "audit@yourdomain.com"
  },
  "Smtp": {
    "Host": "smtp.yourdomain.com",
    "Port": 587,
    "Username": "...",
    "Password": "...",
    "UseSsl": true
  }
}
```

`SmtpOptions.Validate()` checks that `Host` is present and `Port` is in range.

## Templates

Templates are `.cshtml` files compiled in as **embedded resources**. The renderer takes the owning assembly explicitly, so templates live in the consuming project:

```xml
<EmbeddedResource Include="Templates\**\*.cshtml" />
```

```csharp
await emailService.SendTemplatedNoReplyEmailAsync(
    email, "WelcomeEmail", model, typeof(MyMarker).Assembly);
```

## Usage

```csharp
await emailService.SendNoReplyEmailAsync(new Email
{
    To = new List<MailBox> { new() { Email = "user@example.com", Name = "User" } },
    Subject = "Welcome!",
    Body = "<p>Welcome</p>",
    IsHtml = true
});
```

## Gotchas

- `TStuff.Notifications/README.md` still documents a **SendGrid** provider and SendGrid template ids. That provider no longer exists; `NotificationProvider` has a single value, `Smtp`.
- `AddTStuffNotifications()` in `TStuff.Notifications` only *validates* that the `Email` and `Smtp` config sections exist — it registers no services. Always call `AddTStuffNotificationsWithSmtp()` from `TStuff.Notifications.Smtp`.
- `TStuff.Infrastructure.Smtp` is a legacy project containing an unused duplicate `SmtpOptions`. Do not add to it.
- Testing these paths: [testing.md](testing.md).
