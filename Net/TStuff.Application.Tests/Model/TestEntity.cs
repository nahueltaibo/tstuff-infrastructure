using TStuff.Domain.Attributes;
using TStuff.Domain.Entities;

namespace TStuff.Application.Tests.Model
{
    [StoredIn("test-entities")]
    internal class TestEntity : Entity
    {

        [QuickSearchable]
        public string Name { get; internal set; }

        [QuickSearchable]
        public string? Description { get; internal set; }

        public string? NotQuickSearchable { get; internal set; }

        [Encrypted]
        public string SensitiveData { get; internal set; }
    }
}
