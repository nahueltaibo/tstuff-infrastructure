using TStuff.Model.Data;

namespace TStuff.Logic.Abstractions.Operations
{
    public interface IValidateOperation<E> where E : Entity
    {
        Task ValidateAsync(E entity);
        Task ValidateRangeAsync(IEnumerable<E> entities);
    }
}