using TStuff.Model.Data;

namespace TStuff.Logic.Services.Abstractions
{
    public interface IUserEntityReadOnlyService<UE> : IReadOnlyService<UE> where UE : UserEntity
    {
    }
}
