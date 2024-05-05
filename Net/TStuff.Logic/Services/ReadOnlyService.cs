using Microsoft.AspNetCore.Http;
using System.Linq.Expressions;
using System.Reflection;
using System.Text.Json;
using TStuff.Data.Repositories.Abstractions;
using TStuff.Model.Data;
using TStuff.Model.Queries;

namespace TStuff.Logic.Services
{
    public class ReadOnlyService<E> : BaseReadOnlyService<E>, IReadOnlyService<E> where E : Entity
    {
        protected readonly IReadOnlyRepository<E> repository;

        public ReadOnlyService(IReadOnlyRepository<E> repository)
        {
            this.repository = repository;
        }

        public virtual E? GetById(int id)
        {
            return repository.GetById(id);
        }

        public virtual Task<E?> GetByIdAsync(int id)
        {
            return repository.GetByIdAsync(id);
        }

        public virtual IQueryable<E> GetAll()
        {
            return repository.GetAll();
        }

        public virtual async Task<QueryResponse<E>> GetAllAsync(RequestParams? requestParameters = null)
        {
            // Set default query parameters if not provided
            requestParameters ??= new RequestParams();

            // Get IQueryable of entities
            var query = repository.GetAll();

            var filters = DeserializeFilters(requestParameters.Filter);
            query = ApplyFilter(query, filters);

            // Apply sorting if provided
            var sorts = DeserializeSort(requestParameters.Sort);
            query = ApplySort(query, sorts);

            // Get total count before pagination
            var totalCount = query.Count();

            // Apply pagination
            var pageSize = requestParameters.PageSize ?? RequestParams.DefaultPageSize;
            var pageNumber = requestParameters.Page ?? RequestParams.DefaultPage;
            var skipAmount = (pageNumber - 1) * pageSize;

            query = query.Skip(skipAmount).Take(pageSize);

            // Execute query to retrieve paginated data
            var data = query.ToList();

            // Construct and return QueryResponse
            var response = new QueryResponse<E>
            {
                Data = data,
                Metadata = new ResponseMetadata
                {
                    Page = pageNumber,
                    PageSize = pageSize,
                    TotalItems = totalCount,
                    TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
                }
            };

            return await Task.FromResult(response);
        }
    }
}