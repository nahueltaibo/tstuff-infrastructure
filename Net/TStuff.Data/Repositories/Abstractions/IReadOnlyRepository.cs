using TStuff.Model.Data;

namespace TStuff.Data.Repositories.Abstractions
{
    public interface IReadOnlyRepository<E> : 
        IEntityQuery<E>,
        IEntityFinder<E>
        where E : Entity
    {
    }
}
