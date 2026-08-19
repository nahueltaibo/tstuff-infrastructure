using TStuff.Application.Abstractions.Data.Repositories;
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

            // Get IQueryable of entities - this is still deferred execution
            var query = repository
                .GetAll();

            // Apply query operations - these build the expression tree for MongoDB
            query = query.ApplySearchTerm(requestParameters.SearchTerm);
            query = query.ApplyFiltering(DeserializeFilters(requestParameters.Filter));
            query = query.ApplySorting(DeserializeSort(requestParameters.Sort));

            // Get total count before pagination - this executes a count query against the provider
            var totalCount = await CountAsync(repository, query);

            // Apply pagination - limits the data retrieved from the provider
            query = query.ApplyPaging(requestParameters.Page ?? QueryParameters.DefaultPage, requestParameters.PageSize ?? QueryParameters.DefaultPageSize);

            // Execute query to retrieve paginated data - this is where the provider query executes
            var data = await MaterializeAsync(repository, query);

            // Process encryption on the materialized results
            data = ProcessQueryResults(data);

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

            return response;
        }

        /// <summary>
        /// Process query results after materialization (e.g., encryption/decryption)
        /// Override in derived classes if custom post-processing is needed
        /// </summary>
        protected virtual List<E> ProcessQueryResults(List<E> data)
        {
            // Use repository's post-processing method (e.g., for decryption)
            repository.PostProcessQueryResults(data);
            return data;
        }
    }
}
