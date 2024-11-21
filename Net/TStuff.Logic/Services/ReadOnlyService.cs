using TStuff.Data.Repositories.Abstractions;
using TStuff.Logic.Services.Abstractions;
using TStuff.Logic.Services.EntityOperations;
using TStuff.Model.Data;
using TStuff.Model.Queries;

namespace TStuff.Logic.Services
{
    public class ReadOnlyService<E> : BaseReadOnlyService<E>, IReadOnlyService<E> where E : Entity
    {
        private readonly IEntityReader<E> readerService;
        private readonly IEntityQuerier<E> querierService;

        public ReadOnlyService(
            IEntityReader<E> readerService,
            IEntityQuerier<E> querierService)
        {
            this.readerService = readerService;
            this.querierService = querierService;
        }

        public virtual IQueryable<E> GetAll()
        {
            return readerService.GetAll();
        }

        public virtual Task<E?> GetByIdAsync(string id)
        {
            return readerService.GetByIdAsync(id);
        }

        public virtual Task<QueryResponse<E>> GetAllAsync(RequestParameters? parameters = null)
        {
            return querierService.QueryAsync(parameters);
        }
    }
}