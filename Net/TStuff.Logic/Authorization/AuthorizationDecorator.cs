using TStuff.Logic.Abstractions;
using TStuff.Logic.Abstractions.Operations;
using TStuff.Logic.Services.Abstractions;
using TStuff.Model.Data;
using TStuff.Model.Queries;

namespace TStuff.Logic.Services.Authorization
{
    public class AuthorizationDecorator<E> :
        IReadOperation<E>,
        ICreateOperation<E>,
        IUpdateOperation<E>,
        IDeleteOperation<E>,
        IQueryOperation<E>
        where E : Entity
    {
        private readonly IReadOperation<E> reader;
        private readonly IQueryOperation<E> querier;
        private readonly ICreateOperation<E> creator;
        private readonly IUpdateOperation<E> updater;
        private readonly IDeleteOperation<E> deleter;
        private readonly IEntityAuthorizer<E> authorizer;
        private readonly IUserIdProvider userIdProvider;

        public AuthorizationDecorator(
            IReadOperation<E> reader,
            IQueryOperation<E> querier,
            ICreateOperation<E> creator,
            IUpdateOperation<E> updater,
            IDeleteOperation<E> deleter,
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

        public async Task<E> CreateAsync(E entity, CancellationToken cancellationToken = default)
        {
            var userId = await userIdProvider.GetCurrentUserIdAsync();
            await authorizer.EnsureCanCreateAsync(userId, entity);
            return await creator.CreateAsync(entity, cancellationToken);
        }

        public async Task CreateRangeAsync(IEnumerable<E> entities, CancellationToken cancellationToken = default)
        {
            var userId = await userIdProvider.GetCurrentUserIdAsync();
            foreach (var entity in entities)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await authorizer.EnsureCanCreateAsync(userId, entity);
            }
            await creator.CreateRangeAsync(entities, cancellationToken);
        }

        public async Task DeleteAsync(E entity, CancellationToken cancellationToken = default)
        {
            var userId = await userIdProvider.GetCurrentUserIdAsync();
            await authorizer.EnsureCanDeleteAsync(userId, entity);
            await deleter.DeleteAsync(entity, cancellationToken);
        }

        public Task DeleteRangeAsync(IEnumerable<E> entities, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public IQueryable<E> GetAll()
        {
            var userId = userIdProvider.GetCurrentUserIdAsync().GetAwaiter().GetResult();
            return reader.GetAll();
        }

        public async Task<QueryResponse<E>> GetAllAsync(QueryParameters? parameters = null)
        {
            return await QueryAsync(parameters);
        }

        public async Task<E?> GetByIdAsync(string id)
        {
            var entity = await reader.GetByIdAsync(id);
            if (entity == null) return null;

            var userId = await userIdProvider.GetCurrentUserIdAsync();
            await authorizer.EnsureCanReadAsync(userId, entity);

            return entity;
        }

        public async Task<QueryResponse<E>> QueryAsync(QueryParameters? parameters = null)
        {
            var userId = await userIdProvider.GetCurrentUserIdAsync();
            
            var restrictedParameters = authorizer.RestrictToUserAccess(userId, parameters ?? new QueryParameters());

            return await querier.QueryAsync(restrictedParameters);
        }

        public async Task<E> UpdateAsync(E entity, CancellationToken cancellationToken = default)
        {
            var userId = await userIdProvider.GetCurrentUserIdAsync();
            await authorizer.EnsureCanUpdateAsync(userId, entity);
            return await updater.UpdateAsync(entity, cancellationToken);
        }

        public async Task UpdateRangeAsync(IEnumerable<E> entities, CancellationToken cancellationToken = default)
        {
            var userId = await userIdProvider.GetCurrentUserIdAsync();
            foreach (var entity in entities)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await authorizer.EnsureCanUpdateAsync(userId, entity);
            }
            await updater.UpdateRangeAsync(entities, cancellationToken);
        }
    }
}