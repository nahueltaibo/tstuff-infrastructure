using TStuff.Model.Data;

namespace TStuff.Data.Sql.Tests
{
    internal class TestEntity : Entity
    {
        public string Name { get; internal set; }
        public string? Category { get; internal set; }
    }
}
