using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace TStuff.Model.Data
{
	public class Document
	{
		[BsonId]
		[BsonElement("id")]
		[BsonRepresentation(BsonType.String)]
		public string? Id { get; set; }
	}
}