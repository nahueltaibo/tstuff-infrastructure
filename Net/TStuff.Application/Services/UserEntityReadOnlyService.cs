using TStuff.Application.Abstractions.Data.Repositories;
using TStuff.Application.Extensions;
using TStuff.Application.Abstractions.Services;
using TStuff.Domain.Entities;
using TStuff.Domain.Queries;

namespace TStuff.Application.Services
{
    public class UserEntityReadOnlyService<UE> : BaseReadOnlyService<UE>, IUserEntityReadOnlyService<UE> where UE : UserEntity
    {
        private readonly IReadOnlyRepository<UE> repository;
        protected readonly IAuthorizer<UE>? authorizer;
        protected readonly IUserIdProvider userIdProvider;

        public UserEntityReadOnlyService(IReadOnlyRepository<UE> repository, IUserIdProvider userIdProvider, IAuthorizer<UE>? authorizer = null)
        {
            this.repository = repository;
            this.authorizer = authorizer;
            this.userIdProvider = userIdProvider;
        }

        public virtual async Task<IQueryable<UE>> GetAllAsync()
        {
            var query = repository.GetAll();

            if (authorizer != null)
            {
                return await authorizer.ApplyAuthorizationFilter(query);
            }

            return query;
        }

        public virtual async Task<QueryResponse<UE>> GetAllAsync(QueryParameters? requestParameters = null)
        {
            // Set default query parameters if not provided
            requestParameters ??= new QueryParameters();

            // Get IQueryable of entities
            var query = await this.GetAllAsync();

            query = query.ApplySearchTerm(requestParameters.SearchTerm);

            query = query.ApplyFiltering(DeserializeFilters(requestParameters.Filter));

            query = query.ApplySorting(DeserializeSort(requestParameters.Sort));

            // Get total count before pagination - the queryable already carries the authorization filter
            var totalCount = await CountAsync(repository, query);

            query = query.ApplyPaging(requestParameters.Page ?? QueryParameters.DefaultPage, requestParameters.PageSize ?? QueryParameters.DefaultPageSize);

            // Execute query to retrieve paginated data - this is where the provider query executes
            var data = await MaterializeAsync(repository, query);

            // Process encryption on the materialized results
            data = ProcessQueryResults(data);

            // Construct and return QueryResponse
            var response = new QueryResponse<UE>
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

        public virtual async Task<UE?> GetByIdAsync(string id)
        {
            var result = await repository.GetByIdAsync(id);

            if (result != null && authorizer != null)
            {
                await authorizer.EnsureUserCanReadAsync(result);
            }

            return result;
        }

        /// <summary>
        /// Process query results after materialization (e.g., encryption/decryption)
        /// Override in derived classes if custom post-processing is needed
        /// </summary>
        protected virtual List<UE> ProcessQueryResults(List<UE> data)
        {
            // Use repository's post-processing method (e.g., for decryption)
            repository.PostProcessQueryResults(data);
            return data;
        }
    }
}
