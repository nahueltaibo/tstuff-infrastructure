using Microsoft.Extensions.Options;
using TStuff.Auth0.Configuration;
using TStuff.Domain;
using TStuff.Domain.Queries;

namespace TStuff.Auth0.Tests
{
    /// <summary>
    /// Regression coverage for the 2026-09 outage: an incoherent Auth0.AuthenticationApi /
    /// Auth0.ManagementApi / Auth0.Core graph made every deserialized <c>User</c> throw
    /// InvalidCastException. These tests exercise the real SDK clients end-to-end against a
    /// fake HTTP backend, so a future dependency bump that reintroduces the mismatch fails here
    /// instead of in production.
    /// </summary>
    [TestFixture]
    public class Auth0UserServiceTests
    {
        private HttpClient httpClient = null!;
        private FakeAuth0UserService sut = null!;

        [SetUp]
        public void SetUp()
        {
            httpClient = new HttpClient(new FakeAuth0HttpMessageHandler());
            var options = Options.Create(new Auth0Options
            {
                TenantDomain = "fake-tenant.example.com",
                ManagementApiClientId = "fake-client-id",
                ManagementApiClientSecret = "fake-client-secret",
                ManagementApiAudience = "https://fake-tenant.example.com/api/v2/",
            });
            sut = new FakeAuth0UserService(options, httpClient);
        }

        [TearDown]
        public void TearDown() => httpClient.Dispose();

        [Test]
        public async Task GetByXRefCodeAsync_AcquiresTokenAndDeserializesUser_WithoutThrowing()
        {
            User? result = null;

            Assert.DoesNotThrowAsync(async () => result = await sut.GetByXRefCodeAsync("auth0|fake-user"));

            Assert.That(result, Is.Not.Null);
            Assert.That(result!.Id, Is.EqualTo("auth0|fake-user"));
            Assert.That(result.Email, Is.EqualTo("user@example.com"));
        }

        [Test]
        public async Task GetAllAsync_DeserializesUserPage_WithoutThrowing()
        {
            QueryResponse<User>? result = null;

            Assert.DoesNotThrowAsync(async () => result = await sut.GetAllAsync());

            Assert.That(result, Is.Not.Null);
            Assert.That(result!.Data.Single().Id, Is.EqualTo("auth0|fake-user"));
        }
    }
}
