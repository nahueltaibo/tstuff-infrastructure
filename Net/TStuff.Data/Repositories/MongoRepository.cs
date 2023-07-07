using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using Newtonsoft.Json.Linq;
using System.Linq.Expressions;
using TStuff.Model.Configuration;
using TStuff.Model.Data;
using TStuff.Model.Data.Attributes;
using TStuff.Model.Queries;

namespace TStuff.Data.Repositories
{
	public class MongoRepository<D> : IRepository<D> where D : Document
	{
		protected readonly IMongoCollection<D> collection;

		public MongoRepository(IOptions<MongoDbSettings> settings)
		{
			var database = new MongoClient(settings.Value.ConnectionString).GetDatabase(settings.Value.DatabaseName);
			collection = database.GetCollection<D>(GetCollectionName(typeof(D)));
		}

		private protected string GetCollectionName(Type documentType)
		{
			var collectionNameAttribute = (BsonCollectionAttribute?)documentType.GetCustomAttributes(typeof(BsonCollectionAttribute), true)
				.FirstOrDefault();

			if (collectionNameAttribute == null)
			{
				throw new ArgumentException($"The {documentType.Name} model class is missing the BsonCollection attribute." +
										$"This attribute is required for the Repository to discover the associated MongoDb collection.");
			}

			return collectionNameAttribute.CollectionName;
		}

		public virtual IQueryable<D> AsQueryable()
		{
			return collection.AsQueryable();
		}

		public virtual IEnumerable<D> FilterBy(
			Expression<Func<D, bool>> filterExpression)
		{
			return collection.Find(filterExpression).ToEnumerable();
		}

		public virtual IEnumerable<TProjected> FilterBy<TProjected>(
			Expression<Func<D, bool>> filterExpression,
			Expression<Func<D, TProjected>> projectionExpression)
		{
			return collection.Find(filterExpression).Project(projectionExpression).ToEnumerable();
		}

		public virtual Task<D> FindOneAsync(Expression<Func<D, bool>> filterExpression)
		{
			return Task.Run(() => collection.Find(filterExpression).FirstOrDefaultAsync());
		}

		public virtual Task<D> FindByIdAsync(string id)
		{
			return Task.Run(() =>
			{
				var filter = Builders<D>.Filter.Eq(doc => doc.Id, id);
				return collection.Find(filter).SingleOrDefaultAsync();
			});
		}

		public async virtual Task<D> InsertOneAsync(D document)
		{
			document.Id = ObjectId.GenerateNewId().ToString();

			await collection.InsertOneAsync(document);

			return await this.FindByIdAsync(document.Id);
		}

		public virtual async Task InsertManyAsync(ICollection<D> documents)
		{
			foreach (var document in documents)
			{
				document.Id = ObjectId.GenerateNewId().ToString();
			}
			await collection.InsertManyAsync(documents);
		}

		public virtual async Task<D> ReplaceOneAsync(D document)
		{
			var filter = Builders<D>.Filter.Eq(doc => doc.Id, document.Id);

			await collection.FindOneAndReplaceAsync(filter, document);

			return await this.FindByIdAsync(document.Id);
		}

		public async Task<IEnumerable<D>> ReplaceManyAsync(IEnumerable<D> documents)
		{
			var bulkWriteModels = new List<ReplaceOneModel<D>>();

			foreach (var document in documents)
			{
				var filter = Builders<D>.Filter.Eq("_id", document.Id);
				var replacement = new ReplaceOneModel<D>(filter, document) { IsUpsert = true };
				bulkWriteModels.Add(replacement);
			}

			var bulkWriteOptions = new BulkWriteOptions { IsOrdered = false };
			await collection.BulkWriteAsync(bulkWriteModels, bulkWriteOptions);

			// Return the updated documents
			var updatedDocuments = await collection.FindAsync(Builders<D>.Filter.In("_id", documents.Select(d => d.Id)));
			return await updatedDocuments.ToListAsync();
		}

		public Task DeleteOneAsync(Expression<Func<D, bool>> filterExpression)
		{
			return Task.Run(() => collection.FindOneAndDeleteAsync(filterExpression));
		}

		public Task DeleteByIdAsync(string id)
		{
			return Task.Run(() =>
			{
				var filter = Builders<D>.Filter.Eq(doc => doc.Id, id);
				collection.FindOneAndDeleteAsync(filter);
			});
		}

		public Task DeleteManyAsync(Expression<Func<D, bool>> filterExpression)
		{
			return Task.Run(() => collection.DeleteManyAsync(filterExpression));
		}

		public async Task DeleteManyAsync(IEnumerable<D> documents)
		{
			var bulkWriteModels = new List<WriteModel<D>>();

			foreach (var document in documents)
			{
				var filter = Builders<D>.Filter.Eq("_id", document.Id);
				var deleteOneModel = new DeleteOneModel<D>(filter);
				bulkWriteModels.Add(deleteOneModel);
			}

			var bulkWriteOptions = new BulkWriteOptions { IsOrdered = false };
			await collection.BulkWriteAsync(bulkWriteModels, bulkWriteOptions);
		}

		public Task<IEnumerable<Document>> GetAllAsync()
		{
			throw new NotImplementedException();
		}

		public async Task<QueryResponse<D>> FindAsync(QueryParameters queryParameters, string? userId = null)
		{
			var filter = BuildFilter(queryParameters, userId);
			var sort = BuildSort(queryParameters);

			var totalItems = await collection.CountDocumentsAsync(filter);
			var items = await collection.Find(filter)
										 .Sort(sort)
										 .Skip((queryParameters.Page - 1) * queryParameters.PageSize)
										 .Limit(queryParameters.PageSize)
										 .ToListAsync();

			return new QueryResponse<D>
			{
				Data = items,
				Total = (int)totalItems
			};
		}

		private FilterDefinition<D> BuildFilter(QueryParameters queryParameters, string? userId = null)
		{
			var filterParams = queryParameters.Filter;
			var filterBuilder = Builders<D>.Filter;
			var filterDefinition = filterBuilder.Empty;

			if (!string.IsNullOrEmpty(userId))
			{
				filterDefinition &= filterBuilder.Eq("userId", userId);
			}

			if (!string.IsNullOrEmpty(filterParams))
			{
				var jObject = JObject.Parse(filterParams);

				foreach (var property in jObject.Properties())
				{
					var fieldName = property.Name;
					var fieldValue = property.Value;

					if (fieldValue.Type == JTokenType.Object)
					{
						var nestedFilters = GetNestedFilters(fieldValue);
						var nestedFilter = filterBuilder.And(nestedFilters);
						filterDefinition &= filterBuilder.Eq(fieldName, nestedFilter);
					}
					else if (fieldValue.Type == JTokenType.Array)
					{
						if (fieldName == "id")
						{
							var fieldValues = fieldValue.ToObject<IEnumerable<string>>();
							filterDefinition = filterBuilder.In(x => x.Id, fieldValues);
							filterDefinition &= filterBuilder.In("_id", fieldValues.Select(id => new ObjectId(id)));
						}
						else
						{
							var fieldValues = fieldValue.ToObject<IEnumerable<object>>();
							filterDefinition &= filterBuilder.In(fieldName, fieldValues);
						}
					}
					else
					{
						//filterDefinition &= filterBuilder.Eq(fieldName, fieldValue.ToObject<object>());
						filterDefinition &= filterBuilder.Regex(fieldName, new BsonRegularExpression(fieldValue?.ToObject<object>()?.ToString(), "i"));
					}
				}
			}
			return filterDefinition;
		}

		private IEnumerable<FilterDefinition<D>> GetNestedFilters(JToken fieldValue)
		{
			var filterBuilder = Builders<D>.Filter;
			var nestedFilters = new List<FilterDefinition<D>>();

			var nestedObject = fieldValue.ToObject<Dictionary<string, object>>();
			if (nestedObject != null)
			{
				foreach (var property in nestedObject)
				{
					nestedFilters.Add(filterBuilder.Eq(property.Key, property.Value));
				}
			}

			return nestedFilters;
		}

		private SortDefinition<D> BuildSort(QueryParameters queryParameters)
		{
			if (string.IsNullOrEmpty(queryParameters.SortOrder) || string.IsNullOrEmpty(queryParameters.SortBy))
			{
				return Builders<D>.Sort.Ascending("id");
			}

			var sortDefinition = queryParameters.SortOrder.ToLower() switch
			{
				"asc" => Builders<D>.Sort.Ascending(queryParameters.SortBy),
				"desc" => Builders<D>.Sort.Descending(queryParameters.SortBy),
				_ => Builders<D>.Sort.Ascending("id"),
			};

			return sortDefinition;
		}
	}
}
