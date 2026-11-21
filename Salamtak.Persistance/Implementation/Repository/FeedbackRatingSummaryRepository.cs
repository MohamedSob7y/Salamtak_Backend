using Microsoft.EntityFrameworkCore;
using Salamtak.Domain.Interfaces.Repository;
using Salamtak.Persistance.Context;

namespace Salamtak.Persistance.Implementation.Repository
{
    public sealed class FeedbackRatingSummaryRepository
        : IFeedbackRatingSummaryRepository
    {
        private readonly SalamtakDBContext _context;

        public FeedbackRatingSummaryRepository(
            SalamtakDBContext context)
        {
            _context = context;
        }

        public async Task<IReadOnlyDictionary<Guid, (int ReviewsCount, double AverageRating)>>
            GetActiveRatingSummariesAsync(
                IReadOnlyCollection<Guid> doctorIds,
                CancellationToken cancellationToken = default)
        {
            if (doctorIds.Count == 0)
            {
                return new Dictionary<Guid, (int ReviewsCount, double AverageRating)>();
            }

            var summaries = await _context.Feedbacks
                .AsNoTracking()
                .Where(feedback =>
                    !feedback.IsDeleted &&
                    doctorIds.Contains(feedback.DoctorId))
                .GroupBy(feedback => feedback.DoctorId)
                .Select(group => new
                {
                    DoctorId = group.Key,
                    ReviewsCount = group.Count(),
                    AverageRating = group.Average(
                        feedback => (double)feedback.Rating)
                })
                .ToListAsync(cancellationToken);

            return summaries.ToDictionary(
                summary => summary.DoctorId,
                summary =>
                    (summary.ReviewsCount, summary.AverageRating));
        }
    }
}
