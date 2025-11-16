using TStuff.Domain.Entities;
using TStuff.Domain.Attributes;

namespace TStuff.Presentation.WebApi.Tests.Model
{
    [StoredIn("test-user-entities")]
    public class TestUserEntity : UserEntity
    {
        [QuickSearchable]
        public string Name { get; internal set; }

        [QuickSearchable]
        public string? Description { get; internal set; }

        public string? NotQuickSearchable { get; internal set; }
    }
}