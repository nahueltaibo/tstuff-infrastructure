using Microsoft.Extensions.Options;
using NUnit.Framework;
using SmtpServer;
using SmtpServer.Mail;
using SmtpServer.Storage;
using System.Buffers;
using TStuff.Notifications.Configuration;
using TStuff.Notifications.Smtp.Configuration;
using TStuff.Notifications.Smtp.Services;
using FluentAssertions;
using MimeKit;
using MailBox = TStuff.Notifications.Models.MailBox;

namespace TStuff.Notifications.Smtp.Tests.Integration
{
    /// <summary>
    /// Integration tests that validate email content by capturing emails sent to a test SMTP server.
    /// Uses SmtpServer library to create an in-memory SMTP server that captures emails for validation.
    /// These tests are self-contained and don't require external SMTP servers like Papercut.
    /// </summary>
    [TestFixture]
    [Category("Integration")]
    [Explicit("Uses in-memory SMTP server for validation")]
    public class SmtpEmailValidationTests
    {
        private SmtpEmailService _emailService = null!;
        private TestSmtpServer _testServer = null!;
        private const int TestSmtpPort = 25025; // Use a different port to avoid conflicts

        [SetUp]
        public async Task Setup()
        {
            // Start test SMTP server
            _testServer = new TestSmtpServer(TestSmtpPort);
            await _testServer.StartAsync();

            // Configure email service to use test server
            var smtpOptions = new SmtpOptions
            {
                Host = "localhost",
                Port = TestSmtpPort,
                Username = "",
                Password = "",
                UseSsl = false
            };

            var emailOptions = new EmailOptions
            {
                NoReplyEmail = "no-reply@test.local",
                NoReplyName = "TStuff Test"
            };

            var sender = new SmtpEmailSender(Options.Create(smtpOptions));
            var renderer = new RazorEmailTemplateRenderer();
            _emailService = new SmtpEmailService(
                sender,
                Options.Create(emailOptions),
                renderer);
        }

        [TearDown]
        public async Task TearDown()
        {
            if (_testServer != null)
                await _testServer.StopAsync();
        }

        [Test]
        public async Task SendNoReplyEmailAsync_WithHtml_ShouldContainExpectedContent()
        {
            // Arrange
            var email = new Models.Email
            {
                To = new List<MailBox>
                {
                    new() { Email = "recipient@example.com", Name = "Test Recipient" }
                },
                Subject = "Test HTML Email",
                Body = "<h1>Test Header</h1><p>This is a test with <strong>bold</strong> text.</p>",
                IsHtml = true
            };

            // Act
            await _emailService.SendNoReplyEmailAsync(email);

            // Wait a bit for email to be processed
            await Task.Delay(500);

            // Assert
            _testServer.ReceivedMessages.Should().HaveCount(1, "exactly one email should be sent");

            var message = _testServer.ReceivedMessages.First();
            message.Subject.Should().Be("Test HTML Email");
            message.From.Should().Contain("no-reply@test.local");
            message.To.Should().Contain("recipient@example.com");
            message.HtmlBody.Should().Contain("<h1>Test Header</h1>");
            message.HtmlBody.Should().Contain("<strong>bold</strong>");
        }

        [Test]
        public async Task SendNoReplyEmailAsync_WithPlainText_ShouldContainExpectedContent()
        {
            // Arrange
            var email = new Models.Email
            {
                To = new List<MailBox>
                {
                    new() { Email = "test@example.com", Name = "Test User" }
                },
                Subject = "Plain Text Test",
                Body = "This is plain text content with important information.",
                IsHtml = false
            };

            // Act
            await _emailService.SendNoReplyEmailAsync(email);

            // Wait for processing
            await Task.Delay(500);

            // Assert
            _testServer.ReceivedMessages.Should().HaveCount(1);

            var message = _testServer.ReceivedMessages.First();
            message.Subject.Should().Be("Plain Text Test");
            message.TextBody.Should().Contain("important information");
        }

        [Test]
        public async Task SendNoReplyEmailAsync_WithMultipleRecipients_ShouldSendToAll()
        {
            // Arrange
            var email = new Models.Email
            {
                To = new List<MailBox>
                {
                    new() { Email = "user1@example.com", Name = "User One" },
                    new() { Email = "user2@example.com", Name = "User Two" }
                },
                Cc = new List<MailBox>
                {
                    new() { Email = "cc@example.com", Name = "CC User" }
                },
                Subject = "Multiple Recipients Test",
                Body = "Test email to multiple recipients",
                IsHtml = false
            };

            // Act
            await _emailService.SendNoReplyEmailAsync(email);

            // Wait for processing
            await Task.Delay(500);

            // Assert
            _testServer.ReceivedMessages.Should().HaveCount(1);

            var message = _testServer.ReceivedMessages.First();
            message.To.Should().Contain("user1@example.com");
            message.To.Should().Contain("user2@example.com");
            message.Cc.Should().Contain("cc@example.com");
        }
    }

    /// <summary>
    /// Test SMTP server that captures emails in memory for validation.
    /// </summary>
    internal class TestSmtpServer
    {
        private readonly SmtpServer.SmtpServer _server;
        private readonly MessageStore _messageStore;
        private CancellationTokenSource? _cancellationTokenSource;

        public List<CapturedMessage> ReceivedMessages => _messageStore.Messages;

        public TestSmtpServer(int port)
        {
            _messageStore = new MessageStore();

            var options = new SmtpServerOptionsBuilder()
                .ServerName("TestSmtpServer")
                .Port(port)
                .Build();

            var serviceProvider = new SmtpServer.ComponentModel.ServiceProvider();
            serviceProvider.Add(_messageStore);

            _server = new SmtpServer.SmtpServer(options, serviceProvider);
        }

        public Task StartAsync()
        {
            _cancellationTokenSource = new CancellationTokenSource();
            _ = _server.StartAsync(_cancellationTokenSource.Token);
            return Task.Delay(500); // Give server time to start
        }

        public Task StopAsync()
        {
            _cancellationTokenSource?.Cancel();
            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// Stores messages in memory and parses them for validation.
    /// </summary>
    internal class MessageStore : IMessageStore
    {
        public List<CapturedMessage> Messages { get; } = new();

        public async Task<SmtpServer.Protocol.SmtpResponse> SaveAsync(ISessionContext context, IMessageTransaction transaction, ReadOnlySequence<byte> buffer, CancellationToken cancellationToken)
        {
            try
            {
                // Convert buffer to stream
                await using var stream = new MemoryStream();
                foreach (var segment in buffer)
                {
                    await stream.WriteAsync(segment, cancellationToken);
                }
                stream.Position = 0;

                // Parse with MimeKit
                var message = await MimeMessage.LoadAsync(stream, cancellationToken);

                // Extract key information
                var captured = new CapturedMessage
                {
                    From = message.From.ToString(),
                    To = string.Join(", ", message.To.Select(t => t.ToString())),
                    Cc = string.Join(", ", message.Cc.Select(c => c.ToString())),
                    Subject = message.Subject,
                    TextBody = message.TextBody,
                    HtmlBody = message.HtmlBody,
                    RawMessage = System.Text.Encoding.UTF8.GetString(buffer.ToArray())
                };

                Messages.Add(captured);

                return SmtpServer.Protocol.SmtpResponse.Ok;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error storing message: {ex.Message}");
                return SmtpServer.Protocol.SmtpResponse.TransactionFailed;
            }
        }
    }

    /// <summary>
    /// Represents a captured email message with parsed content.
    /// </summary>
    internal class CapturedMessage
    {
        public string From { get; set; } = string.Empty;
        public string To { get; set; } = string.Empty;
        public string Cc { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string? TextBody { get; set; }
        public string? HtmlBody { get; set; }
        public string RawMessage { get; set; } = string.Empty;
    }
}
