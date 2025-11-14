using TStuff.Domain.Data;

namespace TStuff.Application.Abstractions.Services
{
    public interface IUserEntityReadOnlyService<UE> : IReadOnlyService<UE> where UE : UserEntity
    {
    }
}
