using Microsoft.AspNetCore.Mvc;
using TStuff.WebApi.Controllers;

namespace TStuff.WebApi.Abstractions
{
    public interface IEnumController<TEnum> where TEnum : Enum
    {
        ActionResult<IEnumerable<EnumItem>> GetAll();
    }
}
