using TStuff.Domain;
using TStuff.Domain.Queries;

namespace TStuff.Application.Abstractions.Services
{
    public interface IUserService
    {
        Task<User?> GetByXRefCodeAsync(string xRefCode);
        Task<QueryResponse<User>> GetAllAsync(int? page = 1);
    }
}
