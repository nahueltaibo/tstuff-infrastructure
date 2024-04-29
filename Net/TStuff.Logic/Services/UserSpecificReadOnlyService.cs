using TStuff.Data.Repositories.Abstractions;
using TStuff.Model.Data;

namespace TStuff.Logic.Services
{
    public class UserSpecificReadOnlyService<UE> : ReadOnlyService<UE>, IReadOnlyService<UE> where UE : UserEntity
    {
        public UserSpecificReadOnlyService(IUserSpecificReadOnlyRepository<UE> repository) : base(repository)
        {
        }
    }
}
