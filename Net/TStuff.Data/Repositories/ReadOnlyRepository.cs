using TStuff.Data.Repositories.Abstractions;
using TStuff.Model.Data;

namespace TStuff.Data.Repositories
{
    public class ReadOnlyRepository<E> : IReadOnlyRepository<E> where E : Entity
    {
        private readonly IEntityQuery<E> query;
        private readonly IEntityFinder<E> finder;

        public ReadOnlyRepository(
            IEntityQuery<E> query,
            IEntityFinder<E> finder)
        {
            this.query = query;
            this.finder = finder;
        }

        public IQueryable<E> GetAll() => query.GetAll();

        public Task<E?> GetByIdAsync(string id) => finder.GetByIdAsync(id);

        public Task<IEnumerable<E>> GetByIdsAsync(IEnumerable<string> ids) => finder.GetByIdsAsync(ids);
    }
}