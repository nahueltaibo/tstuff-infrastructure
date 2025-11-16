using Microsoft.Extensions.Options;
using TStuff.Application.Abstractions.Services;
using TStuff.Domain.Configuration;

namespace TStuff.Application.Services
{
    public class JobAuthenticationService : IJobAuthenticationService
    {
        private readonly JobAuthenticationOptions _options;

        public JobAuthenticationService(IOptions<JobAuthenticationOptions> options)
        {
            _options = options.Value;
        }

        public string GetJobUserId()
        {
            return _options.SystemUserId;
        }
    }
}
