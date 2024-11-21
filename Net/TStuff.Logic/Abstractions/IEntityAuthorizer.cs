using TStuff.Model.Data;

namespace TStuff.Logic.Services.Abstractions
{
    public interface IEntityAuthorizer<E> where E : Entity
    {
        Task EnsureCanReadAsync(string userId, E entity);
        Task EnsureCanUpdateAsync(string userId, E entity);
        Task EnsureCanDeleteAsync(string userId, E entity);
        Task EnsureCanCreateAsync(string userId, E entity);

        // For filtering collections
        IQueryable<E> RestrictToUserAccess(string userId, IQueryable<E> query);
    }
}
