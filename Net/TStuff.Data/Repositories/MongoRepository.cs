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

        /// <summary>
        /// Finds all documents in the collection
        /// </summary>
        /// <param name="filter"></param>
        /// <param name="sort"></param>
        /// <param name="page">The size of each page (if any) default is 50</param>
        /// <param name="pageSize">If pagesize is 0, then all records will be returned</param>
        /// <returns></returns>
        public async Task<QueryResponse<D>> FindAsync(
            FilterDefinition<D>? filter = null,
            SortDefinition<D>? sort = null,
            int page = 1,
            int pageSize = 50)
        {
            var totalItems = await collection.CountDocumentsAsync(filter);

            var search = collection
                .Find(filter)
                .Sort(sort);

            if (pageSize > 0)
            {
                search = search
                    .Skip((page - 1) * pageSize)
                    .Limit(pageSize);
            }

            var items = await search.ToListAsync();

            return new QueryResponse<D>
            {
                Data = items,
                Metadata = new ResponseMetadata
                {
                    Page = page,
                    PageSize = pageSize,
                    TotalItems = totalItems,
                    TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize)
                }
            };
        }
    }
}
