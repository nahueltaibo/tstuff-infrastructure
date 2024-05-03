using TStuff.Data.Repositories.Abstractions;
using TStuff.Logic.Services.Abstractions;
using TStuff.Model.Data;

namespace TStuff.Logic.Services
{
    public class UserEntityService<UE> : Service<UE>, IUserEntityService<UE> where UE : UserEntity
    {
        public UserEntityService(IRepository<UE> repository) : base(repository)
        {
        }
    }
}
