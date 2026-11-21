using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Salamtak.Domain.Interfaces.Repository
{
    public interface IFeedbackRatingSummaryRepository
    {
        Task<IReadOnlyDictionary<Guid, (int ReviewsCount, double AverageRating)>>
            GetActiveRatingSummariesAsync(
                IReadOnlyCollection<Guid> doctorIds,
                CancellationToken cancellationToken = default);
    }
}
