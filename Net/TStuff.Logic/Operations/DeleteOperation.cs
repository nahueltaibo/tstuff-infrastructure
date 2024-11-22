using TStuff.Data.Repositories.Abstractions;
using TStuff.Logic.Abstractions.Operations;
using TStuff.Model.Data;
using TStuff.Model.Exceptions;

namespace TStuff.Logic.EntityOperations
{
    public class DeleteOperation<TEntity> : IDeleteOperation<TEntity> 
        where TEntity : Entity
    {
        private readonly IDeleteRepository<TEntity> _remover;
        private readonly IReadRepository<TEntity> _finder;

        public DeleteOperation(
            IDeleteRepository<TEntity> remover,
            IReadRepository<TEntity> finder)
        {
            _remover = remover;
            _finder = finder;
        }

        public async Task DeleteAsync(TEntity entity, CancellationToken cancellationToken = default)
        {
            if (entity == null)
            {
                throw new BadRequestException($"{typeof(TEntity).Name} cannot be null");
            }

            if (string.IsNullOrEmpty(entity.Id))
            {
                throw new BadRequestException($"{typeof(TEntity).Name} ID cannot be empty");
            }

            var existingEntity = await _finder.ReadByIdAsync(entity.Id);
            if (existingEntity == null)
            {
                throw new NotFoundException(typeof(TEntity).Name, entity.Id);
            }

            await _remover.DeleteAsync(entity);
        }

        public async Task DeleteRangeAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default)
        {
            if (entities == null)
            {
                throw new BadRequestException($"{typeof(TEntity).Name} collection cannot be null");
            }

            var entityList = entities.ToList();
            if (!entityList.Any())
            {
                return;
            }

            foreach (var entity in entityList)
            {
                if (entity == null)
                {
                    throw new BadRequestException($"{typeof(TEntity).Name} cannot be null");
                }

                if (string.IsNullOrEmpty(entity.Id))
                {
                    throw new BadRequestException($"{typeof(TEntity).Name} ID cannot be empty");
                }

                var existingEntity = await _finder.ReadByIdAsync(entity.Id);
                if (existingEntity == null)
                {
                    throw new NotFoundException(typeof(TEntity).Name, entity.Id);
                }
            }

            foreach (var entity in entityList)
            {
                await _remover.DeleteAsync(entity);
            }
        }
    }
} 