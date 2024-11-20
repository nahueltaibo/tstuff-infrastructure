using System.Net;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using SendGrid;
using SendGrid.Helpers.Mail;
using TStuff.Notifications.Configuration;
using TStuff.Notifications.Email.Providers.SendGrid;
using TStuff.Notifications.Models;
using ISendGridClient = TStuff.Notifications.Email.Providers.SendGrid.ISendGridClient;

namespace TStuff.Notifications.Tests.Email.Providers.SendGrid
{
    [TestFixture]
    public class SendGridEmailServiceTests
    {
        private Mock<ISendGridClient> _mockSendGridClient;
        private Mock<IOptions<EmailOptions>> _mockEmailOptions;
        private Mock<IOptions<SendGridOptions>> _mockSendGridOptions;
        private SendGridEmailService _service;

        [SetUp]
        public void Setup()
        {
            _mockSendGridClient = new Mock<ISendGridClient>();
            _mockEmailOptions = new Mock<IOptions<EmailOptions>>();
            _mockSendGridOptions = new Mock<IOptions<SendGridOptions>>();

            _mockEmailOptions.Setup(x => x.Value).Returns(new EmailOptions 
            { 
                NoReplyEmail = "noreply@test.com",
                NoReplyName = "No Reply"
            });
            
            _mockSendGridOptions.Setup(x => x.Value).Returns(new SendGridOptions 
            { 
                ApiKey = "test-api-key" 
            });

            _service = new SendGridEmailService(
                _mockEmailOptions.Object,
                _mockSendGridOptions.Object,
                _mockSendGridClient.Object
            );
        }

        [Test]
        public async Task SendAsync_ValidEmail_SendsEmail()
        {
            // Arrange
            var email = new Models.Email
            {
                Subject = "Test Subject",
                Body = "Test Body",
                From = new MailBox { Email = "from@test.com", Name = "From Test" },
                To = new List<MailBox> { new MailBox { Email = "to@test.com", Name = "To Test" } }
            };

            var response = new Response(HttpStatusCode.Accepted, null, null);
            _mockSendGridClient
                .Setup(x => x.SendEmailAsync(It.IsAny<SendGridMessage>(), default))
                .ReturnsAsync(response);

            // Act & Assert
            await _service.SendAsync(email);

            _mockSendGridClient.Verify(
                x => x.SendEmailAsync(It.IsAny<SendGridMessage>(), default),
                Times.Once
            );
        }

        [Test]
        public async Task SendAsync_FailedResponse_ThrowsException()
        {
            // Arrange
            var email = new Models.Email
            {
                Subject = "Test Subject",
                Body = "Test Body",
                From = new MailBox { Email = "from@test.com", Name = "From Test" },
                To = new List<MailBox> { new MailBox { Email = "to@test.com", Name = "To Test" } }
            };

            var response = new Response(HttpStatusCode.BadRequest, new StringContent("Error details"), null);
            _mockSendGridClient
                .Setup(x => x.SendEmailAsync(It.IsAny<SendGridMessage>(), default))
                .ReturnsAsync(response);

            // Act & Assert
            var exception = Assert.ThrowsAsync<Exception>(async () => 
                await _service.SendAsync(email));
            
            Assert.Multiple(() =>
            {
                Assert.That(exception.Message, Does.Contain("Failed to send email"));
                Assert.That(exception.Message, Does.Contain(HttpStatusCode.BadRequest.ToString()));
            });
        }

        [Test]
        public async Task SendNoReplyEmailAsync_ValidEmail_SendsWithNoReplyAddress()
        {
            // Arrange
            var email = new Models.Email
            {
                Subject = "Test Subject",
                Body = "Test Body",
                To = new List<MailBox> { new MailBox { Email = "to@test.com", Name = "To Test" } }
            };

            var response = new Response(HttpStatusCode.Accepted, null, null);
            _mockSendGridClient
                .Setup(x => x.SendEmailAsync(It.IsAny<SendGridMessage>(), default))
                .ReturnsAsync(response);

            // Act
            await _service.SendNoReplyEmailAsync(email);

            // Assert
            _mockSendGridClient.Verify(
                x => x.SendEmailAsync(
                    It.Is<SendGridMessage>(msg => 
                        msg.From.Email == "noreply@test.com" && 
                        msg.From.Name == "No Reply"),
                    default),
                Times.Once
            );
        }

        [Test]
        public async Task SendTemplatedEmailAsync_ValidEmail_SendsTemplatedEmail()
        {
            // Arrange
            var email = new Models.Email
            {
                Subject = "Test Subject",
                Body = "Test Body",
                From = new MailBox { Email = "from@test.com", Name = "From Test" },
                To = new List<MailBox> { new MailBox { Email = "to@test.com", Name = "To Test" } }
            };

            var templateData = new { Name = "Test" };
            var templateId = "template-123";

            var response = new Response(HttpStatusCode.Accepted, null, null);
            _mockSendGridClient
                .Setup(x => x.SendEmailAsync(It.IsAny<SendGridMessage>(), default))
                .ReturnsAsync(response);

            // Act
            await _service.SendTemplatedEmailAsync(email, templateId, templateData);

            // Assert
            _mockSendGridClient.Verify(
                x => x.SendEmailAsync(
                    It.Is<SendGridMessage>(msg => 
                        msg.TemplateId == templateId && 
                        msg.HtmlContent != null),
                    default),
                Times.Once
            );
        }
    }
}