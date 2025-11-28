using MongoDB.Driver;

namespace TStuff.Infrastructure.Data.Mongo.Migrations
{
    public interface IMigration
    {
        int Version { get; }
        string Description { get; }
        Task UpAsync(IMongoDatabase database);
        Task DownAsync(IMongoDatabase database);
    }
}
