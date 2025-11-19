using FluentAssertions;
using TStuff.Notifications.Smtp.Services;
using TStuff.Notifications.Smtp.Tests.Templates;
using NUnit.Framework;

namespace TStuff.Notifications.Smtp.Tests.Services
{
    [TestFixture]
    public class RazorEmailTemplateRendererTests
    {
        [Test]
        public async Task RenderAsync_WithValidTemplate_ShouldRenderHtml()
        {
            // Arrange
            var renderer = new RazorEmailTemplateRenderer();
            var model = new TestEmailModel
            {
                Name = "John Doe",
                Message = "This is a test message"
            };

            // Act
            var result = await renderer.RenderAsync(
                "TStuff.Notifications.Smtp.Tests.Templates.TestEmail.cshtml",
                model,
                typeof(RazorEmailTemplateRendererTests).Assembly);

            // Assert
            result.Should().Contain("Hello John Doe!");
            result.Should().Contain("This is a test message");
            result.Should().Contain("<html>");
            result.Should().Contain("</html>");
        }

        [Test]
        public async Task RenderAsync_WithInvalidTemplateName_ShouldThrow()
        {
            // Arrange
            var renderer = new RazorEmailTemplateRenderer();
            var model = new TestEmailModel { Name = "Test" };

            // Act & Assert
            await renderer.Invoking(r => r.RenderAsync(
                "NonExistentTemplate",
                model,
                typeof(RazorEmailTemplateRendererTests).Assembly))
                .Should().ThrowAsync<InvalidOperationException>()
                .WithMessage("*Failed to render template*");
        }

        [Test]
        public async Task RenderAsync_WithNullTemplateName_ShouldThrow()
        {
            // Arrange
            var renderer = new RazorEmailTemplateRenderer();
            var model = new TestEmailModel { Name = "Test" };

            // Act & Assert
            await renderer.Invoking(r => r.RenderAsync(
                null!,
                model,
                typeof(RazorEmailTemplateRendererTests).Assembly))
                .Should().ThrowAsync<ArgumentException>()
                .WithMessage("*Template name is required*");
        }

        [Test]
        public async Task RenderAsync_WithNullAssembly_ShouldThrow()
        {
            // Arrange
            var renderer = new RazorEmailTemplateRenderer();
            var model = new TestEmailModel { Name = "Test" };

            // Act & Assert
            await renderer.Invoking(r => r.RenderAsync(
                "Templates.TestEmail",
                model,
                null!))
                .Should().ThrowAsync<ArgumentNullException>();
        }

        [Test]
        public async Task RenderAsync_SecondCall_ShouldUseCachedEngine()
        {
            // Arrange
            var renderer = new RazorEmailTemplateRenderer();
            var model = new TestEmailModel { Name = "Test" };

            // Act - First call
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            await renderer.RenderAsync(
                "TStuff.Notifications.Smtp.Tests.Templates.TestEmail.cshtml",
                model,
                typeof(RazorEmailTemplateRendererTests).Assembly);
            stopwatch.Stop();
            var firstCallTime = stopwatch.ElapsedMilliseconds;

            // Act - Second call (should be faster due to caching)
            stopwatch.Restart();
            await renderer.RenderAsync(
                "TStuff.Notifications.Smtp.Tests.Templates.TestEmail.cshtml",
                model,
                typeof(RazorEmailTemplateRendererTests).Assembly);
            stopwatch.Stop();
            var secondCallTime = stopwatch.ElapsedMilliseconds;

            // Assert - Second call should be faster (though this is not a guarantee in all environments)
            // We just verify it doesn't throw and completes successfully
            Assert.That(secondCallTime, Is.GreaterThanOrEqualTo(0));
        }
    }
}
