using TStuff.Model.Data;

namespace TStuff.Logic.Services.Abstractions
{
    public interface IEntityReader<E> where E : Entity
    {
        IQueryable<E> GetAll();
        Task<E?> GetByIdAsync(string id);
    }
} 