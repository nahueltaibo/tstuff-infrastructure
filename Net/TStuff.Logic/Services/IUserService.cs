using TStuff.Model;

namespace TStuff.Logic.Services
{
	public interface IUserService
	{
		//Task<IEnumerable<User>> GetAllAsync();

		Task<User> GetByIdAsync(string id);
	}
}