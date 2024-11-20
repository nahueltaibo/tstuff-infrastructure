using TStuff.Model.Data;

namespace TStuff.Logic.Services.Abstractions
{
    public interface IReadOnlyService<E> :
        IEntityReader<E>
        where E : Entity
    {
    }
}