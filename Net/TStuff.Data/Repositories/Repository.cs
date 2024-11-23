using TStuff.Data.Repositories.Abstractions;
using TStuff.Model.Data;

namespace TStuff.Data.Repositories
{
    public class Repository<E> : ReadOnlyRepository<E>, IRepository<E> where E : Entity
    {
        private readonly IEntityInserter<E> inserter;
        private readonly IEntityModifier<E> modifier;
        private readonly IEntityRemover<E> remover;

        public Repository(
            IEntityQuery<E> query,
            IEntityFinder<E> finder,
            IEntityInserter<E> inserter,
            IEntityModifier<E> modifier,
            IEntityRemover<E> remover) : base(query, finder)
        {
            this.inserter = inserter;
            this.modifier = modifier;
            this.remover = remover;
        }

        public Task AddAsync(E entity) => inserter.AddAsync(entity);
        public Task AddRangeAsync(IEnumerable<E> entities) => inserter.AddRangeAsync(entities);
        public Task UpdateAsync(E entity) => modifier.UpdateAsync(entity);
        public Task UpdateRangeAsync(IEnumerable<E> entities) => modifier.UpdateRangeAsync(entities);
        public Task DeleteAsync(E entity) => remover.DeleteAsync(entity);
        public Task DeleteRangeAsync(IEnumerable<E> entities) => remover.DeleteRangeAsync(entities);
    }
} 