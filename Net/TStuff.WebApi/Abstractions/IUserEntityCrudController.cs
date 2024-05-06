using TStuff.Model.Data;

namespace TStuff.WebApi.Abstractions
{
    public interface IUserEntityCrudController<UE> : ICrudController<UE> where UE : UserEntity
    {

    }
}
