
using Salamtak.Domain.Models.Common_Entity;
using Salamtak.Domain.Specifications;
using System.Linq.Expressions;

namespace Salamtak.Domain.Interfaces.Repository
{
    public interface IGenericRepository<TEntity>where TEntity : BaseEntity
    {
        Task AddAsync(TEntity entity,CancellationToken cancellationToken = default);

        Task AddRangeAsync(IEnumerable<TEntity> entities,CancellationToken cancellationToken = default);

        void Update(TEntity entity);

        void Delete(TEntity entity);

        void SoftDelete(TEntity entity);

        Task<IReadOnlyList<TEntity>> GetAllAsync(CancellationToken cancellationToken = default);

        Task<IReadOnlyList<TEntity>> GetAllAsync(Expression<Func<TEntity, bool>>? condition,CancellationToken cancellationToken = default);

        Task<TEntity?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default);

        Task<TEntity?> FirstOrDefaultAsync(Expression<Func<TEntity, bool>> condition,CancellationToken cancellationToken = default);

        Task<TEntity?> FirstOrDefaultIncludingDeletedAsync( Expression<Func<TEntity, bool>> condition,CancellationToken cancellationToken = default);

        Task<bool> AnyAsync(Expression<Func<TEntity, bool>> condition,CancellationToken cancellationToken = default);

        Task<TEntity?> FirstOrDefaultWithIncludesAsync(Expression<Func<TEntity, bool>> predicate,params Expression<Func<TEntity, object>>[] includes);

        Task<IReadOnlyList<TEntity>> GetAllWithIncludesAsync(Expression<Func<TEntity, bool>> predicate,params Expression<Func<TEntity, object>>[] includes);

        Task<IReadOnlyList<TEntity>> GetAllWithSpecAsync(ISpecification<TEntity> specification,CancellationToken cancellationToken = default);

        Task<TEntity?> GetEntityWithSpecAsync(ISpecification<TEntity> specification,CancellationToken cancellationToken = default);

        Task<int> CountAsync(ISpecification<TEntity> specification,CancellationToken cancellationToken = default);
    }
}
