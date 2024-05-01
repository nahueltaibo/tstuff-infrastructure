using Microsoft.AspNetCore.Mvc;
using TStuff.Logic.Services.Abstractions;
using TStuff.Model.Data;
using TStuff.Model.Queries;
using TStuff.WebApi.Abstractions;

namespace TStuff.WebApi.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public abstract class UserSpecificCrudController<UE> : CrudController<UE>, IUserSpecificCrudController<UE> where UE : UserEntity
    {
        protected UserSpecificCrudController(IUserSpecificService<UE> service) : base(service)
        {
        }
    }
}
