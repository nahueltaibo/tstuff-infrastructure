using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TStuff.Data.Repositories.Abstractions;
using TStuff.Model.Data;
using TStuff.Model.Queries;

namespace TStuff.Data.Sql.Repositories
{
    public class UserSpecificReadOnlySqlRepository<UE> : ReadOnlySqlRepository<UE>, IUserSpecificReadOnlyRepository<UE> where UE : UserEntity
    {
        protected readonly IUserIdProvider userIdProvider;

        public UserSpecificReadOnlySqlRepository(DbContext context, IUserIdProvider userIdProvider, ILogger<ReadOnlySqlRepository<UE>> logger) : base(context, logger)
        {
            this.userIdProvider = userIdProvider;
        }

        public override UE? GetById(int id)
        {
            var result = base.GetById(id);
            if (result?.UserId != userIdProvider.GetUserId())
            {
                logger.LogDebug("Found entity does not belong to the current user, wont be returned");
                return null;
            }
            return result;
        }

        public override async Task<UE?> GetByIdAsync(int id)
        {
            var result = await base.GetByIdAsync(id);
            if (result?.UserId != userIdProvider.GetUserId())
            {
                logger.LogDebug("Found entity does not belong to the current user, wont be returned");
                return null;
            }
            return result;
        }

        public override async Task<IEnumerable<UE>> GetByIdsAsync(IList<int> ids)
        {
            var result = await base.GetByIdsAsync(ids);

            // Ensure we only returns the entities that belong to the current user
            return result.Where(e => e.UserId == userIdProvider.GetUserId());
        }

        public override IQueryable<UE> GetAll()
        {
            return base
                .GetAll()
                .Where(e => e.UserId == userIdProvider.GetUserId());
        }

        public override async Task<QueryResponse<UE>> GetAllAsync(RequestParams? queryParameters = null)
        {
            // Set default query parameters if not provided
            queryParameters ??= new RequestParams();

            // Add the userId as a filter
            queryParameters.Filter.Add(new Filter { Property = "UserId", Value = userIdProvider.GetUserId(), Operation = "eq" });

            return await base.GetAllAsync(queryParameters);
        }
    }
}
