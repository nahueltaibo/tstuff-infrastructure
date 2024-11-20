using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;
using System.Net;
using System.Text.Json;
using TStuff.Model;
using TStuff.Model.Exceptions;
using TStuff.WebApi.Middleware;

namespace TStuff.WebApi.Tests.Middleware
{
    [TestFixture]
    public class ExceptionHandlingMiddlewareTests
    {
        private Mock<ILogger<ExceptionHandlingMiddleware>> _mockLogger = null!;
        private DefaultHttpContext _httpContext = null!;
        private ExceptionHandlingMiddleware _middleware = null!;

        [SetUp]
        public void Setup()
        {
            _mockLogger = new Mock<ILogger<ExceptionHandlingMiddleware>>();
            _httpContext = new DefaultHttpContext();
            _httpContext.Response.Body = new MemoryStream();
        }

        [Test]
        public async Task InvokeAsync_NoException_CallsNextDelegate()
        {
            // Arrange
            var nextDelegateCalled = false;
            RequestDelegate next = (HttpContext context) =>
            {
                nextDelegateCalled = true;
                return Task.CompletedTask;
            };

            _middleware = new ExceptionHandlingMiddleware(next, _mockLogger.Object);

            // Act
            await _middleware.InvokeAsync(_httpContext);

            // Assert
            Assert.That(nextDelegateCalled, Is.True);
            Assert.That(_httpContext.Response.StatusCode, Is.EqualTo((int)HttpStatusCode.OK));
        }

        [Test]
        public async Task InvokeAsync_ValidationException_ReturnsBadRequest()
        {
            // Arrange
            var validationErrors = new Dictionary<string, string>
            {
                { "field1", "error1" }
            };
            var exception = new ValidationException("Validation failed", validationErrors);

            RequestDelegate next = _ => throw exception;
            _middleware = new ExceptionHandlingMiddleware(next, _mockLogger.Object);

            // Act
            await _middleware.InvokeAsync(_httpContext);

            // Assert
            Assert.That(_httpContext.Response.StatusCode, Is.EqualTo((int)HttpStatusCode.BadRequest));
            var response = await GetResponseBody<ErrorResponse>(_httpContext);
            Assert.Multiple(() =>
            {
                Assert.That(response.Message, Is.EqualTo("Validation failed"));
                Assert.That(response.Errors, Is.Not.Null);
                Assert.That(response.Errors!["field1"], Is.EqualTo("error1"));
            });
        }

        [Test]
        public async Task InvokeAsync_NotFoundException_ReturnsNotFound()
        {
            // Arrange
            var exception = new NotFoundException("Resource not found");
            RequestDelegate next = _ => throw exception;
            _middleware = new ExceptionHandlingMiddleware(next, _mockLogger.Object);

            // Act
            await _middleware.InvokeAsync(_httpContext);

            // Assert
            Assert.That(_httpContext.Response.StatusCode, Is.EqualTo((int)HttpStatusCode.NotFound));
            var response = await GetResponseBody<ErrorResponse>(_httpContext);
            Assert.That(response.Message, Is.EqualTo("Resource not found"));
        }

        [Test]
        public async Task InvokeAsync_NotAuthorizedException_ReturnsForbidden()
        {
            // Arrange
            var exception = new NotAuthorizedException("Not authorized");
            RequestDelegate next = _ => throw exception;
            _middleware = new ExceptionHandlingMiddleware(next, _mockLogger.Object);

            // Act
            await _middleware.InvokeAsync(_httpContext);

            // Assert
            Assert.That(_httpContext.Response.StatusCode, Is.EqualTo((int)HttpStatusCode.Forbidden));
            var response = await GetResponseBody<ErrorResponse>(_httpContext);
            Assert.That(response.Message, Is.EqualTo("Not authorized"));
        }

        [Test]
        public async Task InvokeAsync_BadRequestException_ReturnsBadRequest()
        {
            // Arrange
            var exception = new BadRequestException("Bad request");
            RequestDelegate next = _ => throw exception;
            _middleware = new ExceptionHandlingMiddleware(next, _mockLogger.Object);

            // Act
            await _middleware.InvokeAsync(_httpContext);

            // Assert
            Assert.That(_httpContext.Response.StatusCode, Is.EqualTo((int)HttpStatusCode.BadRequest));
            var response = await GetResponseBody<ErrorResponse>(_httpContext);
            Assert.That(response.Message, Is.EqualTo("Bad request"));
        }

        [Test]
        public async Task InvokeAsync_UnhandledException_ReturnsInternalServerError()
        {
            // Arrange
            var exception = new Exception("Unexpected error");
            RequestDelegate next = _ => throw exception;
            _middleware = new ExceptionHandlingMiddleware(next, _mockLogger.Object);

            // Act
            await _middleware.InvokeAsync(_httpContext);

            // Assert
            Assert.That(_httpContext.Response.StatusCode, Is.EqualTo((int)HttpStatusCode.InternalServerError));
            var response = await GetResponseBody<ErrorResponse>(_httpContext);
            Assert.That(response.Message, Is.EqualTo("An internal server error occurred."));
            _mockLogger.Verify(
                x => x.Log(
                    LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => true),
                    exception,
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()
                ),
                Times.Once
            );
        }

        private static async Task<T> GetResponseBody<T>(HttpContext context)
        {
            context.Response.Body.Seek(0, SeekOrigin.Begin);
            using var reader = new StreamReader(context.Response.Body);
            var body = await reader.ReadToEndAsync();
            return JsonSerializer.Deserialize<T>(body, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            })!;
        }
    }
} 