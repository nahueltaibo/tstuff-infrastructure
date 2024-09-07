using TStuff.Model.Attributes;
using TStuff.Model.Data;

namespace TStuff.Logic.Tests.Model
{
    [StoredIn("test-entities")]
    internal class TestEntity : Entity
    {

        [QuickSearchable]
        public string Name { get; internal set; }

        [QuickSearchable]
        public string? Description { get; internal set; }

        public string? NotQuickSearchable { get; internal set; }
    }
}
