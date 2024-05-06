using TStuff.Data.Repositories.Abstractions;
using TStuff.Logic.Services.Abstractions;
using TStuff.Model.Data;
using TStuff.Model.Queries;

namespace TStuff.Logic.Services
{
    public class UserEntityReadOnlyService<UE> : BaseReadOnlyService<UE>, IUserEntityReadOnlyService<UE> where UE : UserEntity
    {
        private readonly IReadOnlyRepository<UE> repository;
        protected readonly IUserIdProvider userIdProvider;

        public UserEntityReadOnlyService(IReadOnlyRepository<UE> repository, IUserIdProvider userIdProvider)
        {
            this.repository = repository;
            this.userIdProvider = userIdProvider;
        }

        public virtual IQueryable<UE> GetAll()
        {
            return repository
                .GetAll()
                .Where(ue => ue.UserId == userIdProvider.GetUserId());
        }

        public virtual async Task<QueryResponse<UE>> GetAllAsync(RequestParams? requestParameters = null)
        {
            // Set default query parameters if not provided
            requestParameters ??= new RequestParams();

            // Get IQueryable of entities
            var query = repository.GetAll();

            // Apply filters
            var filters = DeserializeFilters(requestParameters.Filter);
            AddUserIdFilterIfneeded(filters);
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
            var response = new QueryResponse<UE>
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

        private void AddUserIdFilterIfneeded(IList<Filter> filters)
        {
            var userFilter = filters.FirstOrDefault(f => f.Property != null && f.Property.ToLower() == "userid");

            // Add the userid filter if it doesn't exist
            if (userFilter == null)
            {
                userFilter = new Filter
                {
                    Property = "UserId",
                    Value = userIdProvider.GetUserId(),
                    Operation = "eq"
                };
                filters.Add(userFilter);
            }
            else
            {
                userFilter.Value = userIdProvider.GetUserId();
                userFilter.Operation = "eq";
            }
        }

        public virtual UE? GetById(int id)
        {
            var result = repository.GetById(id);

            if (result == null || result.UserId != userIdProvider.GetUserId())
            {
                return null;
            }
            return result;
        }

        public virtual async Task<UE?> GetByIdAsync(int id)
        {
            var result = await repository.GetByIdAsync(id);
            if (result == null || result.UserId != userIdProvider.GetUserId())
            {
                return null;
            }
            return result;
        }
    }
}
