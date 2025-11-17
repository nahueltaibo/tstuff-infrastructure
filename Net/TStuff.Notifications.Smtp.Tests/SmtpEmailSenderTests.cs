using FluentAssertions;
using Microsoft.Extensions.Options;
using TStuff.Notifications.Models;
using TStuff.Notifications.Smtp.Configuration;
using NUnit.Framework;

namespace TStuff.Notifications.Smtp.Tests
{
    [TestFixture]
    public class SmtpEmailSenderTests
    {
        private SmtpOptions _validOptions = null!;

        [SetUp]
        public void Setup()
        {
            _validOptions = new SmtpOptions
            {
                Host = "smtp.test.com",
                Port = 587,
                Username = "test@example.com",
                Password = "password123",
                UseSsl = true
            };
        }

        [Test]
        public void Constructor_WithValidOptions_ShouldNotThrow()
        {
            // Arrange & Act
            var sender = new SmtpEmailSender(Options.Create(_validOptions));

            // Assert
            sender.Should().NotBeNull();
        }

        [Test]
        public void Constructor_WithInvalidOptions_ShouldThrow()
        {
            // Arrange
            var invalidOptions = new SmtpOptions
            {
                Host = "", // Invalid
                Port = 587,
                Username = "test@example.com",
                Password = "password123"
            };

            // Act & Assert
            FluentActions.Invoking(() => new SmtpEmailSender(Options.Create(invalidOptions)))
                .Should().Throw<ArgumentException>()
                .WithMessage("*Host is required*");
        }

        [Test]
        public async Task SendAsync_WithNullEmail_ShouldThrow()
        {
            // Arrange
            var sender = new SmtpEmailSender(Options.Create(_validOptions));

            // Act & Assert
            await sender.Invoking(s => s.SendAsync(null!))
                .Should().ThrowAsync<ArgumentNullException>();
        }

        [Test]
        public async Task SendAsync_WithNoRecipients_ShouldThrow()
        {
            // Arrange
            var sender = new SmtpEmailSender(Options.Create(_validOptions));
            var email = new Models.Email
            {
                From = new MailBox { Email = "from@example.com", Name = "From User" },
                To = new List<MailBox>(), // Empty
                Subject = "Test",
                Body = "Test body"
            };

            // Act & Assert
            await sender.Invoking(s => s.SendAsync(email))
                .Should().ThrowAsync<ArgumentException>()
                .WithMessage("*at least one recipient*");
        }

        [Test]
        public async Task SendAsync_WithNullRecipients_ShouldThrow()
        {
            // Arrange
            var sender = new SmtpEmailSender(Options.Create(_validOptions));
            var email = new Models.Email
            {
                From = new MailBox { Email = "from@example.com", Name = "From User" },
                To = null!, // Null
                Subject = "Test",
                Body = "Test body"
            };

            // Act & Assert
            await sender.Invoking(s => s.SendAsync(email))
                .Should().ThrowAsync<ArgumentException>()
                .WithMessage("*at least one recipient*");
        }

        // Note: Testing actual SMTP sending would require a real SMTP server
        // or integration tests with Papercut/MailHog. These tests focus on
        // input validation and configuration. Integration tests for actual
        // sending are in the Integration folder.
    }
}
