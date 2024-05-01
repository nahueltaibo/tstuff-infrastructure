using TStuff.Model.Data;

namespace TStuff.WebApi.Abstractions
{
    public interface IUserSpecificCrudController<UE> : IUserSpecificReadOnlyController<UE> where UE : UserEntity
    {
    }
}
