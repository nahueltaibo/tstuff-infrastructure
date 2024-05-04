using TStuff.Logic.Services.Abstractions;
using TStuff.Model.Data;
using TStuff.WebApi.Abstractions;

namespace TStuff.WebApi.Controllers
{
    public class UserEntityReadOnlyController<UE> : ReadOnlyController<UE>, IUserEntityReadOnlyController<UE>
        where UE : UserEntity
    {
        protected new readonly IUserEntityReadOnlyService<UE> service;

        public UserEntityReadOnlyController(IUserEntityReadOnlyService<UE> service) : base(service)
        {
            this.service = service;
        }
    }
}
