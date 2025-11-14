using Microsoft.AspNetCore.Mvc;
using TStuff.Presentation.WebApi.Controllers;

namespace TStuff.Presentation.WebApi.Abstractions
{
    public interface IEnumController<TEnum> where TEnum : Enum
    {
        ActionResult<IEnumerable<EnumItem>> GetAll();
    }
}
