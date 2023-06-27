using Microsoft.AspNetCore.Mvc;
using TStuff.Logic.Extensions;

namespace TStuff.WebApi.Controllers
{
	[ApiController]
	[Route("[controller]")]

	public abstract class EnumController<TEnum> : ControllerBase where TEnum : Enum
	{
		[HttpGet]
		public async Task<ActionResult<IEnumerable<EnumItem>>> GetAll()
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
