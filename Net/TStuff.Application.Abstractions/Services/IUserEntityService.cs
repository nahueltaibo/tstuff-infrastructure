using TStuff.Model.Data;

namespace TStuff.Application.Abstractions.Services
{
    public interface IUserEntityService<UE> : IService<UE>, IUserEntityReadOnlyService<UE> where UE : UserEntity
    {
    }
}
