using TStuff.Model.Data;

namespace TStuff.Logic.Services.Abstractions
{
    public interface IUserEntityService<UE> : IService<UE>, IUserEntityReadOnlyService<UE> where UE : UserEntity
    {
    }
}
