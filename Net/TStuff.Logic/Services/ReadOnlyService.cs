using TStuff.Data.Repositories.Abstractions;
using TStuff.Logic.Extensions;
using TStuff.Logic.Services.Abstractions;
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

        public virtual E? GetById(string id)
        {
            return repository.GetById(id);
        }

        public virtual Task<E?> GetByIdAsync(string id)
        {
            return repository.GetByIdAsync(id);
        }

        public virtual IQueryable<E> GetAll()
        {
            return repository.GetAll();
        }

        public virtual async Task<QueryResponse<E>> GetAllAsync(RequestParameters? requestParameters = null)
        {
            // Set default query parameters if not provided
            requestParameters ??= new RequestParameters();

            // Get IQueryable of entities
            var query = repository
                .GetAll();

            query = query.ApplySearchTerm(requestParameters.SearchTerm);
            query = query.ApplyFiltering(DeserializeFilters(requestParameters.Filter));
            query = query.ApplySorting(DeserializeSort(requestParameters.Sort));

            // Get total count before pagination
            var totalCount = query.Count();

            query = query.ApplyPaging(requestParameters.Page ?? RequestParameters.DefaultPage, requestParameters.PageSize ?? RequestParameters.DefaultPageSize);

            // Execute query to retrieve paginated data
            var data = query.ToList();

            // Construct and return QueryResponse
            var response = new QueryResponse<E>
            {
                Data = data,
                Metadata = new ResponseMetadata
                {
                    Page = requestParameters.Page ?? RequestParameters.DefaultPage,
                    PageSize = requestParameters.PageSize ?? RequestParameters.DefaultPageSize,
                    TotalItems = totalCount,
                    TotalPages = (int)Math.Ceiling(totalCount / (float)(requestParameters.PageSize ?? RequestParameters.DefaultPageSize))
                }
            };

            return await Task.FromResult(response);
        }
    }
}