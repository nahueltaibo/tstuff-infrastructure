using TStuff.Model.Data;

namespace TStuff.Logic.Services.Abstractions
{
    public interface IService<E> : 
        IReadOnlyService<E>,
        IEntityCreator<E>,
        IEntityUpdater<E>,
        IEntityDeleter<E> 
        where E : Entity
    {
    }
}
