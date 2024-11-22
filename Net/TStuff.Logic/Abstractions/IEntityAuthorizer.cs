using TStuff.Model.Data;
using TStuff.Model.Queries;

namespace TStuff.Logic.Services.Abstractions
{
    public interface IEntityAuthorizer<E> where E : Entity
    {
        Task EnsureCanCreateAsync(string userId, E entity);
        Task EnsureCanReadAsync(string userId, E entity);
        Task EnsureCanUpdateAsync(string userId, E entity);
        Task EnsureCanDeleteAsync(string userId, E entity);
        QueryParameters RestrictToUserAccess(string userId, QueryParameters parameters);
    }
}
