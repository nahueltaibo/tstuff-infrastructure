using TStuff.Model.Data;

namespace TStuff.WebApi.Abstractions
{
    public interface IUserSpecificReadOnlyController<E> : IReadOnlyController<E> where E : UserEntity
    {
    }
}
