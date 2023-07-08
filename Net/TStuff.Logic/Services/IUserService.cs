using TStuff.Model;
using TStuff.Model.Queries;

namespace TStuff.Logic.Services
{
	public interface IUserService
	{
		Task<User?> GetByIdAsync(string id);

		Task<QueryResponse<User>> GetAllAsync(int? page = 1);
	}
}