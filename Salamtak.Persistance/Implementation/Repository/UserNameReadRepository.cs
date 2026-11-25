using Microsoft.EntityFrameworkCore;
using Salamtak.Domain.Interfaces.Repository;
using Salamtak.Persistance.Context;

namespace Salamtak.Persistance.Implementation.Repository
{
    public sealed class UserNameReadRepository
        : IUserNameReadRepository
    {
        private readonly SalamtakDBContext _context;

        public UserNameReadRepository(
            SalamtakDBContext context)
        {
            _context = context;
        }

        public async Task<IReadOnlyDictionary<Guid, string?>>
            GetActiveUserNamesAsync(
                IReadOnlyCollection<Guid> userIds,
                CancellationToken cancellationToken = default)
        {
            if (userIds.Count == 0)
            {
                return new Dictionary<Guid, string?>();
            }

            var names = await _context.Users
                .AsNoTracking()
                .Where(user =>
                    !user.IsDeleted &&
                    userIds.Contains(user.Id))
                .Select(user => new
                {
                    user.Id,
                    user.FullName
                })
                .ToListAsync(cancellationToken);

            return names.ToDictionary(
                user => user.Id,
                user => user.FullName);
        }
    }
}
