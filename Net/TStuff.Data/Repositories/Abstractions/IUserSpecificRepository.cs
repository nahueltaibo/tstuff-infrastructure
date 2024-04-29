using TStuff.Model.Data;

namespace TStuff.Data.Repositories.Abstractions
{
    public interface IUserSpecificRepository<UE> : IUserSpecificReadOnlyRepository<UE>, IRepository<UE> where UE : UserEntity
    {
    }
}
