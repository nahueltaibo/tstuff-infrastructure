using Microsoft.AspNetCore.Http;
using TStuff.Logic.Services.Abstractions;
using System.Security.Claims;

namespace TStuff.WebApi.Services
{
    public class HttpContextUserIdProvider : IUserIdProvider
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public HttpContextUserIdProvider(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public Task<string> GetCurrentUserIdAsync()
        {
            var userId = _httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            
            if (string.IsNullOrEmpty(userId))
            {
                throw new UnauthorizedAccessException("User is not authenticated");
            }

            return Task.FromResult(userId);
        }
    }
} 