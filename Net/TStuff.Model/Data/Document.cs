using MongoDB.Bson.Serialization.Attributes;

namespace TStuff.Model.Data
{
	public class Document
	{
		[BsonId]
		public string? Id { get; set; }
	}
}