using TStuff.Model.Data;

namespace TStuff.Logic.Services.Abstractions
{
    public interface IEntityValidator<E> where E : Entity
    {
        Task ValidateAsync(E entity);
        Task ValidateRangeAsync(IEnumerable<E> entities);
    }
} 