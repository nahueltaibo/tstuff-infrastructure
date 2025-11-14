using Microsoft.AspNetCore.Mvc;
using TStuff.Application.Extensions;
using TStuff.Presentation.WebApi.Abstractions;

namespace TStuff.Presentation.WebApi.Controllers
{
    [ApiController]
    [Route("[controller]")]

    public abstract class EnumController<TEnum> : ControllerBase, IEnumController<TEnum> where TEnum : Enum
    {
        [HttpGet]
        public ActionResult<IEnumerable<EnumItem>> GetAll()
        {
            var enumList = new List<EnumItem>();
            foreach (TEnum enumValue in Enum.GetValues(typeof(TEnum)))
            {
                enumList.Add(new EnumItem
                {
                    Id = enumValue.ToInt(),
                    Value = enumValue.ToString()
                });
            }

            Response.Headers.Add("X-Total-Count", enumList.Count().ToString());
            return Ok(enumList);
        }
    }
}
