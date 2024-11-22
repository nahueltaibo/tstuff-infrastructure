namespace TStuff.Data.Mongo.Migrations
{
    public class MigrationHistory
    {
        public string Id { get; set; } = null!;
        public string Name { get; set; } = null!;
        public int Version { get; set; }
        public DateTime ExecutedAt { get; set; }
    }
} 