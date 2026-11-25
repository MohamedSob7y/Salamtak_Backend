using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Salamtak.Domain.Interfaces.Repository
{
    public interface IUserNameReadRepository
    {
        Task<IReadOnlyDictionary<Guid, string?>>
            GetActiveUserNamesAsync(
                IReadOnlyCollection<Guid> userIds,
                CancellationToken cancellationToken = default);
    }
}
