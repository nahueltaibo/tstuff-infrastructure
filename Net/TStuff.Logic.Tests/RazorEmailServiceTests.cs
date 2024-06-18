using Microsoft.Extensions.Options;
using Moq;
using RazorLight;
using System.Net.Mail;
using TStuff.Logic.Services;
using TStuff.Logic.Services.Abstractions;
using TStuff.Model.Configuration;

namespace TStuff.Logic.Tests
{
    public class RazorEmailServiceTests
    {
        private Mock<IRazorLightEngine> mockEngine;
        private Mock<IEmailSender> mockEmailSender;
        private Mock<IOptions<RazorEmailOptions>> mockOptions;
        private RazorEmailOptions options;
        private RazorEmailService service;

        [SetUp]
        public void Setup()
        {
            mockEngine = new Mock<IRazorLightEngine>();
            mockEmailSender = new Mock<IEmailSender>();
            options = new RazorEmailOptions
            {
                SmtpHost = "smtp.your-email-provider.com",
                SmtpPort = 587,
                SmtpUser = "your-email@domain.com",
                SmtpPass = "your-email-password"
            };
            mockOptions = new Mock<IOptions<RazorEmailOptions>>();
            mockOptions.Setup(o => o.Value).Returns(options);

            service = new RazorEmailService(mockEngine.Object, mockEmailSender.Object, mockOptions.Object);
        }


        [Test]
        public async Task SendEmailAsync_SendsEmail()
        {
            // Arrange
            var fromEmail = "from@example.com";
            var toEmail = "to@example.com";
            var subject = "Test Subject";
            var htmlContent = "Test Content";

            var mailMessage = new MailMessage
            {
                From = new MailAddress(fromEmail),
                Subject = subject,
                Body = htmlContent,
                IsBodyHtml = true,
            };
            mailMessage.To.Add(toEmail);

            // Act
            await service.SendEmailAsync(fromEmail, toEmail, subject, htmlContent);

            // Assert
            mockEmailSender.Verify(m => m.SendEmailAsync(It.Is<MailMessage>(msg =>
                msg.From.Address == fromEmail &&
                msg.To[0].Address == toEmail &&
                msg.Subject == subject &&
                msg.Body == htmlContent)), Times.Once);
        }

        [Test]
        public async Task SendTemplatedEmailAsync_GeneratesAndSendsEmail()
        {
            // Arrange
            var fromEmail = "from@example.com";
            var toEmail = "to@example.com";
            var subject = "Test Subject";
            var template = "template";
            var model = new { Name = "Test" };
            var htmlContent = "Rendered HTML content";

            mockEngine.Setup(e => e.CompileRenderAsync(template, model, null))
                      .ReturnsAsync(htmlContent);

            // Act
            await service.SendTemplatedEmailAsync(fromEmail, toEmail, subject, template, model);

            // Assert
            mockEngine.Verify(e => e.CompileRenderAsync(template, model, null), Times.Once);
            mockEmailSender.Verify(m => m.SendEmailAsync(It.Is<MailMessage>(msg =>
                msg.From.Address == fromEmail &&
                msg.To[0].Address == toEmail &&
                msg.Subject == subject &&
                msg.Body == htmlContent)), Times.Once);
        }
    }
}
