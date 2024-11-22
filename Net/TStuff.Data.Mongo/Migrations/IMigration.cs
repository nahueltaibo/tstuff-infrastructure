namespace TStuff.Data.Mongo.Migrations
{
    public interface IMigration
    {
        string Name { get; }
        int Version { get; }
        Task ExecuteAsync();
    }
} 