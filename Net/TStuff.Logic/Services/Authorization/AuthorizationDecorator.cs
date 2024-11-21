using TStuff.Logic.Services.Abstractions;
using TStuff.Model.Data;
using TStuff.Model.Queries;

namespace TStuff.Logic.Services.Authorization
{
    public class AuthorizationDecorator<E> : IEntityReader<E>, IEntityCreator<E>, IEntityUpdater<E>, IEntityDeleter<E>
        where E : Entity
    {
        private readonly IEntityReader<E> reader;
        private readonly IEntityQuerier<E> querier;
        private readonly IEntityCreator<E> creator;
        private readonly IEntityUpdater<E> updater;
        private readonly IEntityDeleter<E> deleter;
        private readonly IEntityAuthorizer<E> authorizer;
        private readonly IUserIdProvider userIdProvider;

        public AuthorizationDecorator(
            IEntityReader<E> reader,
            IEntityQuerier<E> querier,
            IEntityCreator<E> creator,
            IEntityUpdater<E> updater,
            IEntityDeleter<E> deleter,
            IEntityAuthorizer<E> authorizer,
            IUserIdProvider userIdProvider)
        {
            this.reader = reader;
            this.querier = querier;
            this.creator = creator;
            this.updater = updater;
            this.deleter = deleter;
            this.authorizer = authorizer;
            this.userIdProvider = userIdProvider;
        }

        public async Task AddAsync(E entity)
        {
            var userId = await userIdProvider.GetCurrentUserIdAsync();
            await authorizer.EnsureCanCreateAsync(userId, entity);
            await creator.AddAsync(entity);
        }

        public async Task AddRangeAsync(IEnumerable<E> entities)
        {
            var userId = await userIdProvider.GetCurrentUserIdAsync();
            foreach (var entity in entities)
            {
                await authorizer.EnsureCanCreateAsync(userId, entity);
            }
            await creator.AddRangeAsync(entities);
        }

        public async Task DeleteAsync(E entity)
        {
            var userId = await userIdProvider.GetCurrentUserIdAsync();
            await authorizer.EnsureCanDeleteAsync(userId, entity);
            await deleter.DeleteAsync(entity);
        }

        public async Task DeleteRangeAsync(IEnumerable<E> entities)
        {
            var userId = await userIdProvider.GetCurrentUserIdAsync();
            foreach (var entity in entities)
            {
                await authorizer.EnsureCanDeleteAsync(userId, entity);
            }
            await deleter.DeleteRangeAsync(entities);
        }

        public IQueryable<E> GetAll()
        {
            // Note: This is a synchronous method, so we can't do async authorization here
            // The query will be filtered by the authorizer's RestrictToUserAccess method
            var userId = userIdProvider.GetCurrentUserIdAsync().GetAwaiter().GetResult();
            var query = reader.GetAll();
            return authorizer.RestrictToUserAccess(userId, query);
        }

        public async Task<QueryResponse<E>> GetAllAsync(RequestParameters? queryParameters = null)
        {
            var userId = await userIdProvider.GetCurrentUserIdAsync();
            var query = reader.GetAll();
            query = authorizer.RestrictToUserAccess(userId, query);

            return await querier.QueryAsync(queryParameters);
        }

        public async Task<E?> GetByIdAsync(string id)
        {
            var entity = await reader.GetByIdAsync(id);
            if (entity == null) return null;

            var userId = await userIdProvider.GetCurrentUserIdAsync();
            await authorizer.EnsureCanReadAsync(userId, entity);

            return entity;
        }

        public async Task UpdateAsync(E entity)
        {
            var userId = await userIdProvider.GetCurrentUserIdAsync();
            await authorizer.EnsureCanUpdateAsync(userId, entity);
            await updater.UpdateAsync(entity);
        }

        public async Task UpdateRangeAsync(IEnumerable<E> entities)
        {
            var userId = await userIdProvider.GetCurrentUserIdAsync();
            foreach (var entity in entities)
            {
                await authorizer.EnsureCanUpdateAsync(userId, entity);
            }
            await updater.UpdateRangeAsync(entities);
        }
    }
}