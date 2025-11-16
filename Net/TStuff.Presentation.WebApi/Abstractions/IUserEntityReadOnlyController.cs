using TStuff.Domain.Entities;

namespace TStuff.Presentation.WebApi.Abstractions
{
    public interface IUserEntityReadOnlyController<E> : IReadOnlyController<E> where E : UserEntity
    {
    }
}
