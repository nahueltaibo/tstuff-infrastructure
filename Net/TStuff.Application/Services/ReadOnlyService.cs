using TStuff.Application.Abstractions.Repositories;
using TStuff.Application.Extensions;
using TStuff.Application.Abstractions.Services;
using TStuff.Domain.Entities;
using TStuff.Domain.Queries;

namespace TStuff.Application.Services
{
    public class ReadOnlyService<E> : BaseReadOnlyService<E>, IReadOnlyService<E> where E : Entity
    {
        protected readonly IReadOnlyRepository<E> repository;

        public ReadOnlyService(IReadOnlyRepository<E> repository)
        {
            this.repository = repository;
        }

        public virtual Task<E?> GetByIdAsync(string id)
        {
            return repository.GetByIdAsync(id);
        }

        public virtual async Task<IQueryable<E>> GetAllAsync()
        {
            return await Task.FromResult(repository.GetAll());
        }

        public virtual async Task<QueryResponse<E>> GetAllAsync(QueryParameters? requestParameters = null)
        {
            // Set default query parameters if not provided
            requestParameters ??= new QueryParameters();

            // Get IQueryable of entities
            var query = repository
                .GetAll();

            query = query.ApplySearchTerm(requestParameters.SearchTerm);
            query = query.ApplyFiltering(DeserializeFilters(requestParameters.Filter));
            query = query.ApplySorting(DeserializeSort(requestParameters.Sort));

            // Get total count before pagination
            var totalCount = query.Count();

            query = query.ApplyPaging(requestParameters.Page ?? QueryParameters.DefaultPage, requestParameters.PageSize ?? QueryParameters.DefaultPageSize);

            // Execute query to retrieve paginated data
            var data = query.ToList();

            // Construct and return QueryResponse
            var response = new QueryResponse<E>
            {
                Data = data,
                Metadata = new QueryResponseMetadata
                {
                    Page = requestParameters.Page ?? QueryParameters.DefaultPage,
                    PageSize = requestParameters.PageSize ?? QueryParameters.DefaultPageSize,
                    TotalItems = totalCount,
                    TotalPages = (int)Math.Ceiling(totalCount / (float)(requestParameters.PageSize ?? QueryParameters.DefaultPageSize))
                }
            };

            return await Task.FromResult(response);
        }
    }
}
