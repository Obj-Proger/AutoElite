using AutoElite.Application.Payments.Refunds;
using AutoElite.Domain.Enums;

namespace AutoElite.Infrastructure.Persistence.Queries;

/// <summary>Reads what the refund estimate needs, without tracking.</summary>
internal sealed class RefundQueries(AutoEliteDbContext dbContext) : IRefundQueries
{
    /// <inheritdoc />
    public Task<int> CountPlannedTheoryLessonsAsync(Guid contractId, CancellationToken cancellationToken = default)
    {
        var groupIds =
            from studyGroup in dbContext.Set<StudyGroup>().AsNoTracking()
            from enrollment in studyGroup.Enrollments
            where enrollment.ContractId == contractId && enrollment.WithdrawnAtUtc == null
            select studyGroup.Id;

        return dbContext.Set<TheoryLesson>().AsNoTracking()
            .CountAsync(lesson => groupIds.Contains(lesson.GroupId) && lesson.Status != TheoryLessonStatus.Cancelled, cancellationToken);
    }
}
