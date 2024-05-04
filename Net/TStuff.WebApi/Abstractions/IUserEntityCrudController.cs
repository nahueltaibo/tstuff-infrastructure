using TStuff.Model.Data;

namespace TStuff.WebApi.Abstractions
{
    public interface IUserEntityCrudController<UE> : IUserEntityReadOnlyController<UE> where UE : UserEntity
    {
    }
}
