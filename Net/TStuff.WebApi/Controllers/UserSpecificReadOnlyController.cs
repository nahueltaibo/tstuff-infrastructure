using TStuff.Logic.Services.Abstractions;
using TStuff.Model.Data;

namespace TStuff.WebApi.Controllers
{
    public class UserSpecificReadOnlyController<UE> : ReadOnlyController<UE> where UE : UserEntity
    {
        public UserSpecificReadOnlyController(IUserSpecificReadOnlyService<UE> service) : base(service)
        {
        }
    }
}
