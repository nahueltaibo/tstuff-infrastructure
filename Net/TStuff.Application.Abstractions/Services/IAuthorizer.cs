using TStuff.Domain.Entities;

namespace TStuff.Application.Abstractions.Services
{
    public interface IAuthorizer<UE> where UE : UserEntity
    {
        Task<IQueryable<UE>> ApplyAuthorizationFilter(IQueryable<UE> query);

        Task EnsureUserCanReadAsync(UE result);

        Task EnsureUserCanReadAsync(IEnumerable<UE> entities);

        Task EnsureUserCanCreateAsync(UE entity);

        Task EnsureUserCanCreateAsync(IEnumerable<UE> entities);

        Task EnsureUserCanUpdateAsync(UE entity);

        Task EnsureUserCanUpdateAsync(IEnumerable<UE> entities);

        Task EnsureUserCanDeleteAsync(UE entity);

        Task EnsureUserCanDeleteAsync(IEnumerable<UE> entities);
    }
}
