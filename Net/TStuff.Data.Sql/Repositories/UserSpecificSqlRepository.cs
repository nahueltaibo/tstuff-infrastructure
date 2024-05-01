using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TStuff.Data.Repositories.Abstractions;
using TStuff.Model.Data;

namespace TStuff.Data.Sql.Repositories
{
    public class UserSpecificSqlRepository<UE> : SqlRepository<UE>, IUserSpecificRepository<UE> where UE : UserEntity
    {
        protected readonly IUserIdProvider userIdProvider;

        public UserSpecificSqlRepository(DbContext context,
            IUserIdProvider userIdProvider,
            ILogger<UserSpecificSqlRepository<UE>> logger)
            : base(context, logger)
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
            _context.Set<UE>().Add(entity);
            await _context.SaveChangesAsync();
        }

        public override void AddRange(IEnumerable<UE> entities)
        {
            foreach (var entity in entities)
            {
                entity.UserId = userIdProvider.GetUserId();
            }
            _context.Set<UE>().AddRange(entities);
            _context.SaveChanges();
        }

        public override async Task AddRangeAsync(IEnumerable<UE> entities)
        {
            foreach (var entity in entities)
            {
                entity.UserId = userIdProvider.GetUserId();
            }
            _context.Set<UE>().AddRange(entities);
            await _context.SaveChangesAsync();
        }

        public override void Update(UE entity)
        {
            if (entity.UserId != userIdProvider.GetUserId())
            {
                throw new UnauthorizedAccessException("Entity does not belong to the current user");
            }

            _context.Set<UE>().Update(entity);
            _context.SaveChanges();
        }

        public override async Task UpdateAsync(UE entity)
        {
            if (entity.UserId != userIdProvider.GetUserId())
            {
                throw new UnauthorizedAccessException("Entity does not belong to the current user");
            }
            _context.Set<UE>().Update(entity);
            await _context.SaveChangesAsync();
        }

        public override void UpdateRange(IEnumerable<UE> entities)
        {
            foreach (var entity in entities)
            {
                if (entity.UserId != userIdProvider.GetUserId())
                {
                    throw new UnauthorizedAccessException("Entity does not belong to the current user");
                }

                _context.Entry(entity).State = EntityState.Modified;
            }

            _context.SaveChanges();
        }

        public override async Task UpdateRangeAsync(IEnumerable<UE> entities)
        {
            foreach (var entity in entities)
            {
                if (entity.UserId != userIdProvider.GetUserId())
                {
                    throw new UnauthorizedAccessException("Entity does not belong to the current user");
                }
                _context.Entry(entity).State = EntityState.Modified;
            }

            await _context.SaveChangesAsync();
        }

        public override void Delete(UE entity)
        {
            if (entity.UserId != userIdProvider.GetUserId())
            {
                throw new UnauthorizedAccessException("Entity does not belong to the current user");
            }
            _context.Set<UE>().Remove(entity);
            _context.SaveChanges();
        }

        public override async Task DeleteAsync(UE entity)
        {
            if (entity.UserId != userIdProvider.GetUserId())
            {
                throw new UnauthorizedAccessException("Entity does not belong to the current user");
            }

            _context.Set<UE>().Remove(entity);
            await _context.SaveChangesAsync();
        }

        public override async Task DeleteRangeAsync(IEnumerable<UE> entities)
        {
            foreach (var entity in entities)
            {
                if (entity.UserId != userIdProvider.GetUserId())
                {
                    throw new UnauthorizedAccessException("Entity does not belong to the current user");
                }

                _context.Set<UE>().Remove(entity);
            }

            await _context.SaveChangesAsync();
        }
    }
}