using FluentAssertions;
using Microsoft.Extensions.Options;
using TStuff.Notifications.Smtp.Configuration;
using NUnit.Framework;

namespace TStuff.Notifications.Smtp.Tests.Configuration
{
    [TestFixture]
    public class SmtpOptionsTests
    {
        [Test]
        public void Validate_WithValidOptions_ShouldNotThrow()
        {
            // Arrange
            var options = new SmtpOptions
            {
                Host = "smtp.gmail.com",
                Port = 587,
                Username = "test@example.com",
                Password = "password123",
                UseSsl = true
            };

            // Act & Assert
            options.Invoking(o => o.Validate()).Should().NotThrow();
        }

        [Test]
        public void Validate_WithMissingHost_ShouldThrow()
        {
            // Arrange
            var options = new SmtpOptions
            {
                Host = "",
                Port = 587,
                Username = "test@example.com",
                Password = "password123"
            };

            // Act & Assert
            options.Invoking(o => o.Validate())
                .Should().Throw<ArgumentException>()
                .WithMessage("*Host is required*");
        }

        [Test]
        public void Validate_WithInvalidPort_ShouldThrow()
        {
            // Arrange
            var options = new SmtpOptions
            {
                Host = "smtp.gmail.com",
                Port = 0,
                Username = "test@example.com",
                Password = "password123"
            };

            // Act & Assert
            options.Invoking(o => o.Validate())
                .Should().Throw<ArgumentException>()
                .WithMessage("*Port must be between*");
        }

        [Test]
        public void Validate_WithMissingUsername_ShouldThrow()
        {
            // Arrange
            var options = new SmtpOptions
            {
                Host = "smtp.gmail.com",
                Port = 587,
                Username = "",
                Password = "password123"
            };

            // Act & Assert
            options.Invoking(o => o.Validate())
                .Should().Throw<ArgumentException>()
                .WithMessage("*Username is required*");
        }

        [Test]
        public void Validate_WithMissingPassword_ShouldThrow()
        {
            // Arrange
            var options = new SmtpOptions
            {
                Host = "smtp.gmail.com",
                Port = 587,
                Username = "test@example.com",
                Password = ""
            };

            // Act & Assert
            options.Invoking(o => o.Validate())
                .Should().Throw<ArgumentException>()
                .WithMessage("*Password is required*");
        }
    }
}
