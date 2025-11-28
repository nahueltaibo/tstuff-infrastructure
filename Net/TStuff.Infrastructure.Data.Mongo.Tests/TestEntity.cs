using TStuff.Domain.Attributes;
using TStuff.Domain.Entities;

namespace TStuff.Infrastructure.Data.Mongo.Tests
{
    [StoredIn("test-entities")]
    internal class TestEntity : Entity
    {
        [QuickSearchable]
        public string Name { get; set; }
        
        [QuickSearchable]
        public string? Description { get; set; }
        
        public string? NotQuickSearchable { get; set; }
        
        [Encrypted]
        public string SensitiveData { get; set; }
    }
}
