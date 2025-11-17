using FluentAssertions;
using Microsoft.Extensions.Options;
using TStuff.Notifications.Configuration;
using TStuff.Notifications.Models;
using TStuff.Notifications.Smtp.Configuration;
using TStuff.Notifications.Smtp.Services;
using TStuff.Notifications.Smtp.Tests.Templates;
using NUnit.Framework;

namespace TStuff.Notifications.Smtp.Tests.Integration
{
    /// <summary>
    /// Integration tests for SMTP email functionality.
    /// These tests require a local SMTP server running (e.g., Papercut-SMTP on localhost:25).
    /// 
    /// Setup:
    /// - Windows: choco install papercut-smtp
    /// - Cross-platform: docker run -d -p 1025:1025 -p 8025:8025 mailhog/mailhog
    /// 
    /// These tests are marked with [Explicit] so they don't run in CI automatically.
    /// Run manually with: dotnet test --filter "Category=Integration"
    /// </summary>
    [TestFixture]
    [Category("Integration")]
    [Explicit("Requires local SMTP server (Papercut-SMTP or MailHog)")]
    public class SmtpEmailIntegrationTests
    {
        private SmtpEmailService _emailService = null!;

        [SetUp]
        public void Setup()
        {
            // Configure for local SMTP server (Papercut-SMTP or MailHog)
            var smtpOptions = new SmtpOptions
            {
                Host = "localhost",
                Port = 25, // Papercut-SMTP default port (MailHog uses 1025)
                Username = "", // No auth for Papercut-SMTP
                Password = "",
                UseSsl = false
            };

            var emailOptions = new EmailOptions
            {
                NoReplyEmail = "no-reply@pricehunter.ca",
                NoReplyName = "Price Hunter"
            };

            var sender = new SmtpEmailSender(Options.Create(smtpOptions));
            var renderer = new RazorEmailTemplateRenderer();
            _emailService = new SmtpEmailService(
                sender,
                Options.Create(emailOptions),
                renderer);
        }

        [Test]
        public async Task SendNoReplyEmailAsync_WithPlainText_ShouldSendSuccessfully()
        {
            // Arrange
            var email = new Models.Email
            {
                To = new List<MailBox>
                {
                    new() { Email = "test@example.com", Name = "Test User" }
                },
                Subject = "Plain Text Test Email",
                Body = "This is a plain text test email sent from TStuff integration tests.",
                IsHtml = false
            };

            // Act
            Func<Task> act = async () => await _emailService.SendNoReplyEmailAsync(email);

            // Assert
            await act.Should().NotThrowAsync();
            // Note: Check Papercut-SMTP UI (or MailHog http://localhost:8025) to verify email received
        }

        [Test]
        public async Task SendNoReplyEmailAsync_WithHtml_ShouldSendSuccessfully()
        {
            // Arrange
            var email = new Models.Email
            {
                To = new List<MailBox>
                {
                    new() { Email = "nahueltaibo@gmail.com", Name = "Nahuel Taibo" },
                },
                Subject = "HTML Test Email",
                Body = "<html><body><h1>Test Email</h1><p>This is an <strong>HTML</strong> test email.</p><p>Timestamp: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "</p></body></html>",
                IsHtml = true
            };

            // Act
            Func<Task> act = async () => await _emailService.SendNoReplyEmailAsync(email);

            // Assert
            await act.Should().NotThrowAsync();
        }

        [Test]
        public async Task SendNoReplyEmailAsync_WithMultipleRecipients_ShouldSendSuccessfully()
        {
            // Arrange
            var email = new Models.Email
            {
                To = new List<MailBox>
                {
                    new() { Email = "user1@example.com", Name = "User 1" },
                    new() { Email = "user2@example.com", Name = "User 2" }
                },
                Cc = new List<MailBox>
                {
                    new() { Email = "cc@example.com", Name = "CC User" }
                },
                Subject = "Multiple Recipients Test",
                Body = "This email has multiple recipients (To and Cc).",
                IsHtml = false
            };

            // Act
            Func<Task> act = async () => await _emailService.SendNoReplyEmailAsync(email);

            // Assert
            await act.Should().NotThrowAsync();
        }

        [Test]
        public async Task SendTemplatedNoReplyEmailAsync_WithRazorTemplate_ShouldRenderAndSend()
        {
            // Arrange
            var email = new Models.Email
            {
                To = new List<MailBox>
                {
                    new() { Email = "test@example.com", Name = "Test User" }
                },
                Subject = "Templated Email Test"
            };

            var model = new TestEmailModel
            {
                Name = "Integration Test User",
                Message = "This email was rendered from a Razor template and sent via SMTP integration test."
            };

            // Act
            Func<Task> act = async () => await _emailService.SendTemplatedNoReplyEmailAsync(
                email,
                "TStuff.Notifications.Smtp.Tests.Templates.TestEmail.cshtml",
                model,
                typeof(SmtpEmailIntegrationTests).Assembly);

            // Assert
            await act.Should().NotThrowAsync();
            // Check Papercut-SMTP to verify the template was rendered correctly
        }

        [Test]
        public async Task SendAsync_WithInvalidSmtpServer_ShouldThrow()
        {
            // Arrange
            var invalidSmtpOptions = new SmtpOptions
            {
                Host = "invalid-smtp-server.example.com",
                Port = 9999,
                Username = "test",
                Password = "test",
                UseSsl = false
            };

            var emailOptions = new EmailOptions
            {
                NoReplyEmail = "no-reply@test.local",
                NoReplyName = "TStuff Test"
            };

            var sender = new SmtpEmailSender(Options.Create(invalidSmtpOptions));
            var service = new SmtpEmailService(sender, Options.Create(emailOptions));

            var email = new Models.Email
            {
                To = new List<MailBox> { new() { Email = "test@example.com" } },
                Subject = "Test",
                Body = "Test"
            };

            // Act & Assert
            await service.Invoking(s => s.SendNoReplyEmailAsync(email))
                .Should().ThrowAsync<InvalidOperationException>()
                .WithMessage("*Failed to send email via SMTP*");
        }
    }
}
