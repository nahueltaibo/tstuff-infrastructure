using TStuff.Model.Data;

namespace TStuff.WebApi.Abstractions
{
    public interface IUserEntityReadOnlyController<E> : IReadOnlyController<E> where E : UserEntity
    {
    }
}
