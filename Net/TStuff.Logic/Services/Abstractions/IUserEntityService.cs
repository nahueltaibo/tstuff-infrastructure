using TStuff.Model.Data;

namespace TStuff.Logic.Services.Abstractions
{
    public interface IUserEntityService<UE> : IService<UE> where UE : UserEntity
    {
    }
}
