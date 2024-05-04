using Microsoft.AspNetCore.Mvc;
using TStuff.Logic.Services.Abstractions;
using TStuff.Model.Data;
using TStuff.WebApi.Abstractions;

namespace TStuff.WebApi.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public abstract class UserEntityCrudController<UE> : CrudController<UE>, IUserEntityCrudController<UE>
        where UE : UserEntity
    {
        protected new readonly IUserEntityService<UE> service;

        protected UserEntityCrudController(IUserEntityService<UE> service) : base(service)
        {
            this.service = service;
        }
    }
}
