using TStuff.Model.Data;

namespace TStuff.Data.Repositories.Abstractions
{
    public interface IRepository<E> : 
        IReadOnlyRepository<E>,
        IEntityInserter<E>,
        IEntityModifier<E>,
        IEntityRemover<E>
        where E : Entity
    {
    }
}
