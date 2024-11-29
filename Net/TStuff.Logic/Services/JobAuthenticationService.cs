using Microsoft.Extensions.Options;
using TStuff.Logic.Services.Abstractions;
using TStuff.Model.Configuration;

namespace TStuff.Logic.Services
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
