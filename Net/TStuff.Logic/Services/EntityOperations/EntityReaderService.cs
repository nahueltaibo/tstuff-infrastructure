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
        private readonly IQueryStrategy<E> queryStrategy;

        public EntityReaderService(
            IReadOnlyRepository<E> repository,
            IQueryStrategy<E> queryStrategy)
        {
            this.repository = repository;
            this.queryStrategy = queryStrategy;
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

        public async Task<QueryResponse<E>> GetAllAsync(RequestParameters? queryParameters = null)
        {
            queryParameters ??= new RequestParameters();
            var query = repository.GetAll();

            query = queryStrategy.ApplyQuery(query, queryParameters);

            var totalCount = query.Count();
            var data = query.ToList();

            return await Task.FromResult(new QueryResponse<E>
            {
                Data = data,
                Metadata = new ResponseMetadata
                {
                    Page = queryParameters.Page ?? RequestParameters.DefaultPage,
                    PageSize = queryParameters.PageSize ?? RequestParameters.DefaultPageSize,
                    TotalItems = totalCount,
                    TotalPages = (int)Math.Ceiling(totalCount / (float)(queryParameters.PageSize ?? RequestParameters.DefaultPageSize))
                }
            });
        }
    }
}