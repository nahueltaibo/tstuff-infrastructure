using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Options;
using TStuff.WebApi.ProblemDetails;

namespace TStuff.WebApi.Tests.ProblemDetails
{
    [TestFixture]
    public class CustomProblemDetailsFactoryTests
    {
        private CustomProblemDetailsFactory _factory = null!;
        private DefaultHttpContext _httpContext = null!;
        private ApiBehaviorOptions _options = null!;

        [SetUp]
        public void Setup()
        {
            _options = new ApiBehaviorOptions();
            var optionsWrapper = Options.Create(_options);
            _factory = new CustomProblemDetailsFactory(optionsWrapper);
            _httpContext = new DefaultHttpContext();
        }

        [Test]
        public void CreateProblemDetails_WithAllParameters_ReturnsProblemDetailsWithValues()
        {
            // Arrange
            const int statusCode = 404;
            const string title = "Resource Not Found";
            const string type = "https://example.com/errors/not-found";
            const string detail = "The requested resource was not found";
            const string instance = "/api/resource/123";

            // Act
            var problemDetails = _factory.CreateProblemDetails(
                _httpContext,
                statusCode,
                title,
                type,
                detail,
                instance
            );

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(problemDetails.Status, Is.EqualTo(statusCode));
                Assert.That(problemDetails.Title, Is.EqualTo(title));
                Assert.That(problemDetails.Type, Is.EqualTo(type));
                Assert.That(problemDetails.Detail, Is.EqualTo(detail));
                Assert.That(problemDetails.Instance, Is.EqualTo(instance));
            });
        }

        [Test]
        public void CreateProblemDetails_WithNoParameters_ReturnsDefaultProblemDetails()
        {
            // Act
            var problemDetails = _factory.CreateProblemDetails(_httpContext);

            // Assert
            Assert.That(problemDetails.Status, Is.EqualTo(500));
            Assert.That(problemDetails.Extensions, Does.ContainKey("traceId"));
        }

        [Test]
        public void CreateValidationProblemDetails_WithModelState_ReturnsValidationProblemDetails()
        {
            // Arrange
            var modelState = new ModelStateDictionary();
            modelState.AddModelError("field1", "Error message 1");
            modelState.AddModelError("field2", "Error message 2");

            const int statusCode = 400;
            const string title = "Validation Failed";
            const string type = "https://example.com/errors/validation";
            const string detail = "One or more validation errors occurred";
            const string instance = "/api/resource";

            // Act
            var problemDetails = _factory.CreateValidationProblemDetails(
                _httpContext,
                modelState,
                statusCode,
                title,
                type,
                detail,
                instance
            );

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(problemDetails.Status, Is.EqualTo(statusCode));
                Assert.That(problemDetails.Title, Is.EqualTo(title));
                Assert.That(problemDetails.Type, Is.EqualTo(type));
                Assert.That(problemDetails.Detail, Is.EqualTo(detail));
                Assert.That(problemDetails.Instance, Is.EqualTo(instance));
                Assert.That(problemDetails.Errors, Does.ContainKey("field1"));
                Assert.That(problemDetails.Errors, Does.ContainKey("field2"));
                Assert.That(problemDetails.Errors["field1"], Is.EqualTo(new[] { "Error message 1" }));
                Assert.That(problemDetails.Errors["field2"], Is.EqualTo(new[] { "Error message 2" }));
            });
        }

        [Test]
        public void CreateValidationProblemDetails_WithNullModelState_ThrowsArgumentNullException()
        {
            // Act & Assert
            var exception = Assert.Throws<ArgumentNullException>(() =>
                _factory.CreateValidationProblemDetails(_httpContext, null!));
            
            Assert.That(exception!.ParamName, Is.EqualTo("modelStateDictionary"));
        }

        [Test]
        public void CreateValidationProblemDetails_WithDefaultValues_ReturnsDefaultValidationProblemDetails()
        {
            // Arrange
            var modelState = new ModelStateDictionary();
            modelState.AddModelError("field1", "Error message");

            // Act
            var problemDetails = _factory.CreateValidationProblemDetails(_httpContext, modelState);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(problemDetails.Status, Is.EqualTo(400));
                Assert.That(problemDetails.Errors, Does.ContainKey("field1"));
                Assert.That(problemDetails.Extensions, Does.ContainKey("traceId"));
            });
        }

        [Test]
        public void CreateProblemDetails_WithClientErrorMapping_IncludesClientErrorData()
        {
            // Arrange
            const int statusCode = 404;
            _options.ClientErrorMapping[statusCode] = new ClientErrorData
            {
                Link = "https://example.com/errors/not-found",
                Title = "Not Found"
            };

            // Act
            var problemDetails = _factory.CreateProblemDetails(_httpContext, statusCode);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(problemDetails.Type, Is.EqualTo("https://example.com/errors/not-found"));
                Assert.That(problemDetails.Title, Is.EqualTo("Not Found"));
            });
        }
    }
} 