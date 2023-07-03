using TStuff.Model.Data;

namespace TStuff.Logic.Services
{
	public interface IUserCrudService<D> : ICrudService<D> where D : UserDocument
	{
	}
}
