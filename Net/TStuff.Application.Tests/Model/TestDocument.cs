using TStuff.Domain.Entities;

namespace TStuff.Application.Tests.Model
{
    public class TestDocument : Entity
    {
        public string Name { get; set; }

        public int Value { get; set; }
    }
}