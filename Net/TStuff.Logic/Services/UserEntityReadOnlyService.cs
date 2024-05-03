using TStuff.Data.Repositories.Abstractions;
using TStuff.Logic.Services.Abstractions;
using TStuff.Model.Data;
using TStuff.Model.Queries;

namespace TStuff.Logic.Services
{
    public class UserEntityReadOnlyService<UE> : ReadOnlyService<UE>, IReadOnlyService<UE> where UE : UserEntity
    {
        protected readonly IUserIdProvider userIdProvider;

        public UserEntityReadOnlyService(IReadOnlyRepository<UE> repository, IUserIdProvider userIdProvider) : base(repository)
        {
            this.userIdProvider = userIdProvider;
        }

        public override IQueryable<UE> GetAll()
        {
            return base
                .GetAll()
                .Where(ue => ue.UserId == userIdProvider.GetUserId());
        }

        public override Task<QueryResponse<UE>> GetAllAsync(RequestParams? queryParameters = null)
        {
            //Add a filter by userId so we only returns items relevant to the logged in user
            if (queryParameters == null)
            {
                queryParameters = new RequestParams();
            }

            var userFilter = queryParameters.Filter.FirstOrDefault(f => f.Property != null && f.Property.ToLower() == "userid");

            if (userFilter == null)
            {
                userFilter = new Filter
                {
                    Property = "UserId",
                    Value = userIdProvider.GetUserId(),
                    Operation = "eq"
                };
                queryParameters.Filter.Add(userFilter);
            }
            else
            {
                userFilter.Value = userIdProvider.GetUserId();
                userFilter.Operation = "eq";
            }

            return base.GetAllAsync(queryParameters);
        }

        public override UE? GetById(int id)
        {
            var result = base.GetById(id);
            if (result == null || result.UserId != userIdProvider.GetUserId())
            {
                return null;
            }
            return result;
        }

        public override async Task<UE?> GetByIdAsync(int id)
        {
            var result = await base.GetByIdAsync(id);
            if (result == null || result.UserId != userIdProvider.GetUserId())
            {
                return null;
            }
            return result;
        }
    }
}
