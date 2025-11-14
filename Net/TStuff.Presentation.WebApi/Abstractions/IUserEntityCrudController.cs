using TStuff.Domain.Data;

namespace TStuff.Presentation.WebApi.Abstractions
{
    public interface IUserEntityCrudController<UE> : ICrudController<UE> where UE : UserEntity
    {

    }
}
