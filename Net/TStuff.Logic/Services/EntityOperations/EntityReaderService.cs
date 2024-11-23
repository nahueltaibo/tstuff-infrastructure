using TStuff.Data.Repositories.Abstractions;
using TStuff.Logic.Services.Abstractions;
using TStuff.Model.Data;
using TStuff.Model.Exceptions;
using TStuff.Model.Queries;

namespace TStuff.Logic.Services.EntityOperations
{
    public class EntityReaderService<E> : IEntityReader<E> where E : Entity
    {
        private readonly IReadOnlyRepository<E> repository;

        public EntityReaderService(
            IReadOnlyRepository<E> repository)
        {
            this.repository = repository;
        }

        public IQueryable<E> GetAll()
        {
            return repository.GetAll();
        }

        public async Task<E> GetByIdAsync(string id)
        {
            var entity = await repository.GetByIdAsync(id);
            if (entity == null)
            {
                throw new NotFoundException(typeof(E).Name, id);
            }
            return entity;
        }
    }
}