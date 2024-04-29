using TStuff.Model.Data;

namespace TStuff.Logic.Services.Abstractions
{
    public interface IUserSpecificService<UE> : IService<UE> where UE : UserEntity
    {
    }
}
