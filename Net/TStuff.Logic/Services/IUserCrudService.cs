using TStuff.Logic.Services;
using TStuff.Model.Data;

namespace TStuff.Logic.Services
{
	public interface IUserCrudService<T> : ICrudService<T> where T : Document
	{
	}
}
