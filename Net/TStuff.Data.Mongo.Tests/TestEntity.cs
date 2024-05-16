using TStuff.Model.Attributes;
using TStuff.Model.Data;

namespace TStuff.Data.Mongo.Tests
{
    [StoredIn("testEntities")]
    internal class TestEntity : Entity
    {
        public string Name { get; set; }
    }
}
