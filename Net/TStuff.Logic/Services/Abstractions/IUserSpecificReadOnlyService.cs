using TStuff.Model.Data;

namespace TStuff.Logic.Services.Abstractions
{
    public interface IUserSpecificReadOnlyService<UE> : IReadOnlyService<UE> where UE : UserEntity
    {
    }
}
