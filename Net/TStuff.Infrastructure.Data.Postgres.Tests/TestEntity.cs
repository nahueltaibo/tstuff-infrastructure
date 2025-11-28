using TStuff.Domain.Attributes;
using TStuff.Domain.Entities;

namespace TStuff.Infrastructure.Data.Postgres.Tests
{
    public class TestEntity : Entity
    {
        [QuickSearchable]
        public string Name { get; set; } = string.Empty;
        
        [QuickSearchable]
        public string? Description { get; set; }
        
        public string? NotQuickSearchable { get; set; }
        
        [Encrypted]
        public string SensitiveData { get; set; } = string.Empty;
    }
}
