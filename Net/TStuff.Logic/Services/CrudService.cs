using MongoDB.Bson;
using MongoDB.Driver;
using Newtonsoft.Json.Linq;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Reflection;
using TStuff.Data.Repositories;
using TStuff.Model.Data;
using TStuff.Model.Queries;

namespace TStuff.Logic.Services
{
	public class CrudService<D> : ICrudService<D> where D : Document
	{
		protected readonly IRepository<D> repository;

		public CrudService(IRepository<D> repository)
		{
			this.repository = repository;
		}

		public virtual async Task<D> CreateAsync(D document)
		{
			return await repository.InsertOneAsync(document);
		}


		public virtual async Task<IEnumerable<D>> GetAllByIdAsync(IEnumerable<string> ids)
		{
			string[] idsArray = ids.ToArray();

			var filterBuilder = Builders<D>.Filter;
			var filter = filterBuilder.Empty;

			filter &= filterBuilder.In(d => d.Id, ids);

			var items = await this.repository.FindAsync(filter, null, 1, ids.Count());

			return items.Data;
		}

		public virtual async Task<QueryResponse<D>> GetAllAsync(QueryParameters? queryParameters = null)
		{
			var filter = this.BuildFilter(queryParameters?.Filter);
			var sort = this.BuildSort(queryParameters?.SortBy, queryParameters?.SortOrder);

			return await repository.FindAsync(
				filter,
				sort,
				queryParameters?.Page ?? QueryParameters.DefaultPage,
				queryParameters?.PageSize ?? QueryParameters.DefaultPageSize);
		}

		public virtual async Task<D?> GetByIdAsync(string id)
		{
			var result = await repository.FindByIdAsync(id);

			return result;
		}

		public async Task<D?> GetOneAsync(Expression<Func<D, bool>> value)
		{
			var result = await repository.FindOneAsync(value);

			return result;
		}

		public virtual async Task<D> UpdateAsync(D document)
		{
			return await repository.ReplaceOneAsync(document);
		}

		public virtual async Task<IEnumerable<D>> UpdateManyAsync(IEnumerable<D> documents)
		{
			return await this.repository.ReplaceManyAsync(documents);
		}

		public virtual async Task DeleteAsync(D document)
		{
			await this.DeleteAsync(document.Id);
		}

		public virtual async Task DeleteAsync(string id)
		{
			await repository.DeleteByIdAsync(id);
		}

		protected virtual FilterDefinition<D> BuildFilter(string? filterString)
		{
			var filterBuilder = Builders<D>.Filter;
			var filterDefinition = filterBuilder.Empty;

			if (!string.IsNullOrEmpty(filterString))
			{
				var jObject = JObject.Parse(filterString);

				foreach (var property in jObject.Properties())
				{

					var hasProperty = typeof(D)
						.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase)
						.Any(prop => string.Equals(prop.Name, property.Name, StringComparison.OrdinalIgnoreCase));

					var fieldName = property.Name == "id" ? "_id" : property.Name;
					var fieldValue = property.Value;

					if (!hasProperty)
					{
						// I only want to create filters for properties that exist in the document
						continue;
					}

					if (fieldValue.Type == JTokenType.Object)
					{
						var nestedFilters = GetNestedFilters(fieldValue);
						var nestedFilter = filterBuilder.And(nestedFilters);
						filterDefinition &= filterBuilder.Eq(fieldName, nestedFilter);
					}
					else if (fieldValue.Type == JTokenType.Array)
					{
						var fieldValues = fieldValue.ToObject<IEnumerable<object>>();
						filterDefinition &= filterBuilder.In(fieldName, fieldValues);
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

		protected virtual SortDefinition<D> BuildSort(string sortBy, string sortOrder)
		{
			if (string.IsNullOrEmpty(sortBy) || string.IsNullOrEmpty(sortOrder))
			{
				return Builders<D>.Sort.Ascending("id");
			}

			var sortDefinition = sortOrder.ToLower() switch
			{
				"asc" => Builders<D>.Sort.Ascending(sortBy),
				"desc" => Builders<D>.Sort.Descending(sortBy),
				_ => Builders<D>.Sort.Ascending("id"),
			};

			return sortDefinition;
		}
	}
}
