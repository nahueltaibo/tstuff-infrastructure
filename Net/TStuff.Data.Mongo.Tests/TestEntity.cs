using TStuff.Domain.Attributes;
using TStuff.Domain.Entities;

namespace TStuff.Infrastructure.Mongo.Tests
{
    [StoredIn("test-entities")]
    internal class TestEntity : Entity
    {
        public string Name { get; set; }
        
        [Encrypted]
        public string SensitiveData { get; set; }
    }
}
