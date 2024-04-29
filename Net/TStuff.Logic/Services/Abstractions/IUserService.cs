using TStuff.Model;
using TStuff.Model.Queries;

namespace TStuff.Logic.Services.Abstractions
{
    public interface IUserService
    {
        Task<User?> GetByXRefCodeAsync(string xRefCode);

        Task<QueryResponse<User>> GetAllAsync(int? page = 1);
    }
}