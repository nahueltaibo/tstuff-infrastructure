using TStuff.Model.Data;

namespace TStuff.Persistance.Sql.Tests
{
    internal class TestEntity : Entity
    {
        public string Name { get; internal set; }
        public string? Category { get; internal set; }
    }
}
