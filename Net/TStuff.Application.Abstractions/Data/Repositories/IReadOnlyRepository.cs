using TStuff.Domain.Entities;

namespace TStuff.Application.Abstractions.Data.Repositories
{
    public interface IReadOnlyRepository<E> where E : Entity
    {
        IQueryable<E> GetAll();

        E? GetById(string id);

        Task<E?> GetByIdAsync(string id);

        Task<IEnumerable<E>> GetByIdsAsync(IEnumerable<string> ids);

        IEnumerable<E> GetByIds(IEnumerable<string> ids);

        /// <summary>
        /// Post-process query results after materialization (e.g., decryption)
        /// </summary>
        /// <param name="entities">Collection of entities to process</param>
        void PostProcessQueryResults(IEnumerable<E> entities);
    }
}
