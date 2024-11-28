using TStuff.Model.Data;

namespace TStuff.Logic.Services.Abstractions
{
    public interface IAuthorizer<UE> where UE : UserEntity
    {
        IQueryable<UE> ApplyAuthorizationFilter(IQueryable<UE> query);

        void EnsureUserCanRead(UE result);
        void EnsureUserCanRead(IEnumerable<UE> entities);

        void EnsureUserCanCreate(UE entity);
        void EnsureUserCanCreate(IEnumerable<UE> entities);

        void EnsureUserCanUpdate(UE entity);
        void EnsureUserCanUpdate(IEnumerable<UE> entities);

        void EnsureUserCanDelete(UE entity);
        void EnsureUserCanDelete(IEnumerable<UE> entities);
    }
}
