
using Microsoft.EntityFrameworkCore;
using Salamtak.Domain.Interfaces.Repository;
using Salamtak.Domain.Models.Common_Entity;
using Salamtak.Domain.Specifications;
using Salamtak.Persistance.Context;
using Salamtak.Persistance.Specifications;
using System.Linq.Expressions;

namespace Salamtak.Persistance.Implementation.Repository
{
    public class GenericRepository<TEntity>
        : IGenericRepository<TEntity>
        where TEntity : BaseEntity
    {
        private readonly SalamtakDBContext _context;
        private readonly DbSet<TEntity> _dbSet;

        public GenericRepository(
            SalamtakDBContext context)
        {
            _context = context;
            _dbSet = context.Set<TEntity>();
        }

        public async Task AddAsync(
            TEntity entity,
            CancellationToken cancellationToken = default)
        {
            await _dbSet.AddAsync(
                entity,
                cancellationToken);
        }

        public async Task AddRangeAsync(
            IEnumerable<TEntity> entities,
            CancellationToken cancellationToken = default)
        {
            await _dbSet.AddRangeAsync(
                entities,
                cancellationToken);
        }

        public void Update(TEntity entity)
        {
            entity.UpdatedAt = DateTime.UtcNow;

            _dbSet.Update(entity);
        }

        public void Delete(TEntity entity)
        {
            _dbSet.Remove(entity);
        }

        public void SoftDelete(TEntity entity)
        {
            entity.IsDeleted = true;
            entity.UpdatedAt = DateTime.UtcNow;

            _dbSet.Update(entity);
        }

        public async Task<IReadOnlyList<TEntity>> GetAllAsync(
            CancellationToken cancellationToken = default)
        {
            return await _dbSet
                .Where(entity => !entity.IsDeleted)
                .AsNoTracking()
                .ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<TEntity>> GetAllAsync(
            Expression<Func<TEntity, bool>>? condition,
            CancellationToken cancellationToken = default)
        {
            IQueryable<TEntity> query = _dbSet
                .Where(entity => !entity.IsDeleted);

            if (condition is not null)
            {
                query = query.Where(condition);
            }

            return await query
                .AsNoTracking()
                .ToListAsync(cancellationToken);
        }

        public async Task<TEntity?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            return await _dbSet
                .FirstOrDefaultAsync(
                    entity =>
                        entity.Id == id &&
                        !entity.IsDeleted,
                    cancellationToken);
        }

        public async Task<TEntity?> FirstOrDefaultAsync(
            Expression<Func<TEntity, bool>> condition,
            CancellationToken cancellationToken = default)
        {
            return await _dbSet
                .Where(entity => !entity.IsDeleted)
                .FirstOrDefaultAsync(
                    condition,
                    cancellationToken);
        }

        public async Task<TEntity?>
            FirstOrDefaultIncludingDeletedAsync(
                Expression<Func<TEntity, bool>> condition,
                CancellationToken cancellationToken = default)
        {
            return await _dbSet
                .FirstOrDefaultAsync(
                    condition,
                    cancellationToken);
        }

        public async Task<bool> AnyAsync(
            Expression<Func<TEntity, bool>> condition,
            CancellationToken cancellationToken = default)
        {
            return await _dbSet
                .Where(entity => !entity.IsDeleted)
                .AnyAsync(
                    condition,
                    cancellationToken);
        }

        public async Task<TEntity?>
            FirstOrDefaultWithIncludesAsync(
                Expression<Func<TEntity, bool>> predicate,
                params Expression<Func<TEntity, object>>[] includes)
        {
            IQueryable<TEntity> query = _dbSet
                .Where(entity => !entity.IsDeleted);

            foreach (var include in includes)
            {
                query = query.Include(include);
            }

            return await query
                .FirstOrDefaultAsync(predicate);
        }

        public async Task<IReadOnlyList<TEntity>>
            GetAllWithIncludesAsync(
                Expression<Func<TEntity, bool>> predicate,
                params Expression<Func<TEntity, object>>[] includes)
        {
            IQueryable<TEntity> query = _dbSet
                .Where(entity => !entity.IsDeleted);

            foreach (var include in includes)
            {
                query = query.Include(include);
            }

            return await query
                .Where(predicate)
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<IReadOnlyList<TEntity>>
            GetAllWithSpecAsync(
                ISpecification<TEntity> specification,
                CancellationToken cancellationToken = default)
        {
            var query =
                SpecificationEvaluator<TEntity>
                    .GetQuery(
                        _dbSet.AsQueryable(),
                        specification);

            return await query
                .AsNoTracking()
                .ToListAsync(cancellationToken);
        }

        public async Task<TEntity?>
            GetEntityWithSpecAsync(
                ISpecification<TEntity> specification,
                CancellationToken cancellationToken = default)
        {
            var query =
                SpecificationEvaluator<TEntity>
                    .GetQuery(
                        _dbSet.AsQueryable(),
                        specification);

            return await query
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<int> CountAsync(
            ISpecification<TEntity> specification,
            CancellationToken cancellationToken = default)
        {
            var query =
                SpecificationEvaluator<TEntity>
                    .GetQuery(
                        _dbSet.AsQueryable(),
                        specification,
                        applyPaging: false);

            return await query
                .CountAsync(cancellationToken);
        }
    }
}
