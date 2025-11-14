using FluentAssertions;
using Microsoft.Extensions.Options;
using TStuff.Notifications.Configuration;
using TStuff.Notifications.Email;
using TStuff.Notifications.Models;
using NUnit.Framework;

namespace TStuff.Notifications.Smtp.Tests
{
    [TestFixture]
    public class SmtpEmailServiceTests
    {
        private readonly EmailOptions _emailOptions = new()
        {
            NoReplyEmail = "no-reply@example.com",
            NoReplyName = "Example App"
        };

        [Test]
        public async Task SendNoReplyEmailAsync_ShouldSetFromAddress()
        {
            // Arrange
            var mockSender = new MockEmailSender();
            var service = new SmtpEmailService(
                mockSender,
                Options.Create(_emailOptions));

            var email = new Models.Email
            {
                To = new List<MailBox> { new() { Email = "test@example.com" } },
                Subject = "Test",
                Body = "Test body"
            };

            // Act
            await service.SendNoReplyEmailAsync(email);

            // Assert
            email.From.Should().NotBeNull();
            email.From!.Email.Should().Be(_emailOptions.NoReplyEmail);
            email.From.Name.Should().Be(_emailOptions.NoReplyName);
            mockSender.SentEmails.Should().ContainSingle();
        }

        [Test]
        public async Task SendAsync_WithNullEmail_ShouldThrow()
        {
            // Arrange
            var mockSender = new MockEmailSender();
            var service = new SmtpEmailService(
                mockSender,
                Options.Create(_emailOptions));

            // Act & Assert
            await service.Invoking(s => s.SendAsync(null!))
                .Should().ThrowAsync<ArgumentNullException>();
        }

        [Test]
        public async Task SendTemplatedEmailAsync_WithoutRenderer_ShouldThrow()
        {
            // Arrange
            var mockSender = new MockEmailSender();
            var service = new SmtpEmailService(
                mockSender,
                Options.Create(_emailOptions),
                templateRenderer: null);

            var email = new Models.Email
            {
                To = new List<MailBox> { new() { Email = "test@example.com" } },
                Subject = "Test"
            };

            // Act & Assert
            await service.Invoking(s => s.SendTemplatedEmailAsync(
                email, 
                "TestTemplate", 
                new { Name = "Test" }, 
                typeof(SmtpEmailServiceTests).Assembly))
                .Should().ThrowAsync<InvalidOperationException>()
                .WithMessage("*Template rendering is not configured*");
        }

        private class MockEmailSender : IEmailSender
        {
            public List<Models.Email> SentEmails { get; } = new();

            public Task SendAsync(Models.Email email)
            {
                SentEmails.Add(email);
                return Task.CompletedTask;
            }
        }
    }
}
