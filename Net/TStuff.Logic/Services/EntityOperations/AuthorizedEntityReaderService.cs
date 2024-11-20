using TStuff.Data.Repositories.Abstractions;
using TStuff.Logic.Services.Abstractions;
using TStuff.Model.Data;
using TStuff.Model.Queries;

namespace TStuff.Logic.Services.EntityOperations
{
    public class AuthorizedEntityReaderService<E> : IEntityReader<E> where E : Entity
    {
        private readonly IReadOnlyRepository<E> repository;
        private readonly IQueryStrategy<E> queryStrategy;
        private readonly IEntityAuthorizer<E> authorizer;
        private readonly IUserIdProvider userIdProvider;

        public AuthorizedEntityReaderService(
            IReadOnlyRepository<E> repository,
            IQueryStrategy<E> queryStrategy,
            IEntityAuthorizer<E> authorizer,
            IUserIdProvider userIdProvider)
        {
            this.repository = repository;
            this.queryStrategy = queryStrategy;
            this.authorizer = authorizer;
            this.userIdProvider = userIdProvider;
        }

        public async Task<E?> GetByIdAsync(string id)
        {
            var entity = await repository.GetByIdAsync(id);
            if (entity == null) return null;

            var userId = await userIdProvider.GetCurrentUserIdAsync();
            await authorizer.EnsureCanReadAsync(userId, entity);

            return entity;
        }

        public async Task<QueryResponse<E>> GetAllAsync(RequestParameters? queryParameters = null)
        {
            queryParameters ??= new RequestParameters();
            var query = repository.GetAll();

            var userId = await userIdProvider.GetCurrentUserIdAsync();
            query = authorizer.RestrictToUserAccess(userId, query);

            query = queryStrategy.ApplyQuery(query, queryParameters);

            var totalCount = query.Count();
            var data = query.ToList();

            return new QueryResponse<E>
            {
                Data = data,
                Metadata = new ResponseMetadata
                {
                    Page = queryParameters.Page ?? RequestParameters.DefaultPage,
                    PageSize = queryParameters.PageSize ?? RequestParameters.DefaultPageSize,
                    TotalItems = totalCount,
                    TotalPages = (int)Math.Ceiling(totalCount / (float)(queryParameters.PageSize ?? RequestParameters.DefaultPageSize))
                }
            };
        }

        public IQueryable<E> GetAll()
        {
            // Note: This is a synchronous method, so we can't do async authorization here
            // The query will be filtered by the authorizer's RestrictToUserAccess method
            var userId = userIdProvider.GetCurrentUserIdAsync().GetAwaiter().GetResult();
            var query = repository.GetAll();
            return authorizer.RestrictToUserAccess(userId, query);
        }
    }
}