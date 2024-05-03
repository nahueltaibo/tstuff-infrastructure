using Auth0.ManagementApi.Models;
using TStuff.Data.Repositories.Abstractions;
using TStuff.Logic.Services.Abstractions;
using TStuff.Model.Data;
using TStuff.Model.Exceptions;
using TStuff.Model.Queries;

namespace TStuff.Logic.Services
{
    public class UserEntityService<UE> : Service<UE>, IUserEntityService<UE> where UE : UserEntity
    {
        protected readonly IUserIdProvider userIdProvider;

        public UserEntityService(IRepository<UE> repository, IUserIdProvider userIdProvider) : base(repository)
        {
            this.userIdProvider = userIdProvider;
        }

        public override void Add(UE entity)
        {
            entity.UserId = userIdProvider.GetUserId();
            base.Add(entity);
        }

        public override async Task AddAsync(UE entity)
        {
            entity.UserId = userIdProvider.GetUserId();
            await base.AddAsync(entity);
        }

        public override void AddRange(IEnumerable<UE> entities)
        {
            foreach (var entity in entities)
            {
                entity.UserId = userIdProvider.GetUserId();
            }
            base.AddRange(entities);
        }

        public override async Task AddRangeAsync(IEnumerable<UE> entities)
        {
            foreach (var entity in entities)
            {
                entity.UserId = userIdProvider.GetUserId();
            }
            await base.AddRangeAsync(entities);
        }

        public override void Delete(UE entity)
        {
            if (userIdProvider.GetUserId() != entity.UserId)
            {
                throw new NotAuthorizedException($"User not authorized to delete entity with id {entity.Id}");
            }
            base.Delete(entity);
        }

        public override async Task DeleteAsync(UE entity)
        {
            if (userIdProvider.GetUserId() != entity.UserId)
            {
                throw new NotAuthorizedException($"User not authorized to delete entity with id {entity.Id}");
            }
            await base.DeleteAsync(entity);
        }

        public override async Task DeleteRangeAsync(IList<UE> entities)
        {
            foreach (var entity in entities)
            {
                if (userIdProvider.GetUserId() != entity.UserId)
                {
                    throw new NotAuthorizedException($"User not authorized to delete entity with id {entity.Id}");
                }
            }
            await base.DeleteRangeAsync(entities);
        }

        public override void Update(UE entity)
        {
            if (userIdProvider.GetUserId() != entity.UserId)
            {
                throw new NotAuthorizedException($"User not authorized to delete entity with id {entity.Id}");
            }

            base.Update(entity);
        }

        public override async Task UpdateAsync(UE entity)
        {
            if (userIdProvider.GetUserId() != entity.UserId)
            {
                throw new NotAuthorizedException($"User not authorized to delete entity with id {entity.Id}");
            }
            await base.UpdateAsync(entity);
        }

        public override void UpdateRange(IEnumerable<UE> entities)
        {
            foreach (var entity in entities)
            {
                if (userIdProvider.GetUserId() != entity.UserId)
                {
                    throw new NotAuthorizedException($"User not authorized to delete entity with id {entity.Id}");
                }
            }
            base.UpdateRange(entities);
        }

        public override async Task UpdateRangeAsync(IEnumerable<UE> entities)
        {
            foreach (var entity in entities)
            {
                if (userIdProvider.GetUserId() != entity.UserId)
                {
                    throw new NotAuthorizedException($"User not authorized to delete entity with id {entity.Id}");
                }
            }
            await base.UpdateRangeAsync(entities);
        }
    }
}
