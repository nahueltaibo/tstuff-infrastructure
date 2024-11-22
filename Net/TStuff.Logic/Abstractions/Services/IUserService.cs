using TStuff.Model;
using TStuff.Model.Queries;

namespace TStuff.Logic.Abstractions.Services
{
    public interface IUserService
    {
        Task<User?> GetByXRefCodeAsync(string xRefCode);
        Task<QueryResponse<User>> GetAllAsync(int? page = 1);
    }
}