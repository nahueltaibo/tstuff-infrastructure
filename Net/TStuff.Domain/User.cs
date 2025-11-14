#nullable disable warnings

using TStuff.Domain.Entities;

namespace TStuff.Domain
{
    public class User : Entity
    {
        /// <summary>
        /// The id of the user on the external system
        /// </summary>
        public string XRefCode { get; set; }

        public string Name { get; set; }

        public string FullName { get; set; }

        public string Email { get; set; }

        public string PhoneNumber { get; set; }

        public string Picture { get; set; }

        public DateTime? CreatedAt { get; set; }

        public string LastIpAddress { get; set; }

        public DateTime? LastLogin { get; set; }

        public string LoginsCount { get; set; }

        public bool? EmailVerified { get; set; }

        public bool? PhoneVerified { get; set; }
    }
}
