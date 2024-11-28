using TStuff.Logic.Services.Abstractions;
using TStuff.Model.Data;
using TStuff.Model.Exceptions;

namespace TStuff.Logic.Services
{
    public class OwnerAuthorizer<UE> : IAuthorizer<UE> where UE : UserEntity
    {
        private readonly IUserIdProvider userIdProvider;

        public OwnerAuthorizer(IUserIdProvider userIdProvider)
        {
            this.userIdProvider = userIdProvider;
        }

        public IQueryable<UE> ApplyAuthorizationFilter(IQueryable<UE> query)
        {
            var userId = userIdProvider.GetUserId();
            return query.Where(ue => ue.OwnerId == userId);
        }

        public void EnsureUserCanRead(UE entity)
        {
            EnsureUserOwnsEntity(entity);
        }

        public void EnsureUserCanRead(IEnumerable<UE> entities)
        {
            EnsureUserOwnsEntities(entities);
        }

        public void EnsureUserCanCreate(UE entity)
        {
            EnsureUserOwnsEntity(entity);
        }

        public void EnsureUserCanCreate(IEnumerable<UE> entities)
        {
            EnsureUserOwnsEntities(entities);
        }

        public void EnsureUserCanUpdate(UE entity)
        {
            EnsureUserOwnsEntity(entity);
        }

        public void EnsureUserCanUpdate(IEnumerable<UE> entities)
        {
            EnsureUserOwnsEntities(entities);
        }

        public void EnsureUserCanDelete(UE entity)
        {
            EnsureUserOwnsEntity(entity);
        }

        public void EnsureUserCanDelete(IEnumerable<UE> entities)
        {
            EnsureUserOwnsEntities(entities);
        }

        private void EnsureUserOwnsEntity(UE entity, string? userId = null)
        {
            userId = userId ?? userIdProvider.GetUserId();
            if (entity != null && entity.OwnerId != userId)
            {
                throw new NotAuthorizedException($"User {userId} cant access {typeof(UE).Name} {entity.Id}");
            }
        }

        private void EnsureUserOwnsEntities(IEnumerable<UE> entities)
        {
            var userId = userIdProvider.GetUserId();
            foreach (var entity in entities)
            {
                EnsureUserOwnsEntity(entity, userId);
            }
        }
    }
}
