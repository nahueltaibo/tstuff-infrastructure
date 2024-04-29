using TStuff.Data.Repositories.Abstractions;
using TStuff.Logic.Services.Abstractions;
using TStuff.Model.Data;

namespace TStuff.Logic.Services
{
    public class UserSpecificService<UE> : Service<UE>, IUserSpecificService<UE> where UE : UserEntity
    {
        public UserSpecificService(IUserSpecificRepository<UE> repository) : base(repository)
        {
        }
    }
}
