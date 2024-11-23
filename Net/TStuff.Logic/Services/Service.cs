using TStuff.Data.Repositories.Abstractions;
using TStuff.Logic.Services.Abstractions;
using TStuff.Logic.Services.EntityOperations;
using TStuff.Model.Data;
using TStuff.Model.Queries;

namespace TStuff.Logic.Services
{
    public class Service<E> : ReadOnlyService<E>, IService<E> where E : Entity
    {
        private readonly IEntityCreator<E> creatorService;
        private readonly IEntityDeleter<E> deleterService;
        private readonly IEntityUpdater<E> updaterService;

        public Service(
            IEntityReader<E> readerService,
            IEntityQuerier<E> querierService,
            IEntityCreator<E> creatorService,
            IEntityDeleter<E> deleterService,
            IEntityUpdater<E> updaterService)
            : base(readerService, querierService)
        {
            this.creatorService = creatorService;
            this.deleterService = deleterService;
            this.updaterService = updaterService;
        }

        public virtual Task AddAsync(E entity)
        {
            return creatorService.AddAsync(entity);
        }

        public virtual Task AddRangeAsync(IEnumerable<E> entities)
        {
            return creatorService.AddRangeAsync(entities);
        }

        public virtual Task DeleteAsync(E entity)
        {
            return deleterService.DeleteAsync(entity);
        }

        public virtual Task DeleteRangeAsync(IEnumerable<E> entities)
        {
            return deleterService.DeleteRangeAsync(entities);
        }

        public virtual Task UpdateAsync(E entity)
        {
            return updaterService.UpdateAsync(entity);
        }

        public virtual Task UpdateRangeAsync(IEnumerable<E> entities)
        {
            return updaterService.UpdateRangeAsync(entities);
        }
    }
}
