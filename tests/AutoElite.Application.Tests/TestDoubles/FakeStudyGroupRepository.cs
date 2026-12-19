using AutoElite.Application.StudyGroups;
using AutoElite.Domain.Entities;

namespace AutoElite.Application.Tests.TestDoubles;

internal sealed class FakeStudyGroupRepository : InMemoryRepository<StudyGroup>, IStudyGroupRepository
{
    public Task<IReadOnlyList<StudyGroup>> GetWithCurrentMemberAsync(Guid contractId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<StudyGroup>>(
            [.. Items.Where(group => group.Enrollments.Any(enrollment => enrollment.ContractId == contractId && enrollment.IsCurrent))]);

    public Task<IReadOnlyList<StudyGroup>> GetActiveOfCourseAsync(Guid courseId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<StudyGroup>>([.. Items.Where(group => group.CourseId == courseId && group.IsActive)]);

    public Task<IReadOnlyList<StudyGroup>> GetOfContractsAsync(
        IReadOnlyCollection<Guid> contractIds, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<StudyGroup>>(
            [.. Items.Where(group => group.Enrollments.Any(enrollment => contractIds.Contains(enrollment.ContractId)))]);
}
