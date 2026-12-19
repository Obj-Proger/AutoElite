using AutoElite.Application.Theory;
using AutoElite.Domain.Entities;

namespace AutoElite.Application.Tests.TestDoubles;

internal sealed class FakeClassroomRepository : InMemoryRepository<Classroom>, IClassroomRepository
{
    public Task<IReadOnlyList<Classroom>> GetAllAsync(Guid? branchId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Classroom>>(
            [.. Items.Where(classroom => branchId is null || classroom.BranchId == branchId).OrderBy(classroom => classroom.Name)]);

    public Task<bool> NameTakenAsync(Guid branchId, string name, Guid? exceptId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.Any(classroom =>
            classroom.BranchId == branchId && classroom.Id != exceptId
            && string.Equals(classroom.Name, name.Trim(), StringComparison.OrdinalIgnoreCase)));
}

internal sealed class FakeNonWorkingDayRepository : InMemoryRepository<NonWorkingDay>, INonWorkingDayRepository
{
    public Task<IReadOnlyList<NonWorkingDay>> GetAsync(DateOnly? from, DateOnly? to, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<NonWorkingDay>>(
            [.. Items.Where(day => (from is null || day.EndDate >= from) && (to is null || day.StartDate <= to)).OrderBy(day => day.StartDate)]);
}

internal sealed class FakeTopicMaterialRepository : InMemoryRepository<TopicMaterial>, ITopicMaterialRepository
{
    public Task<IReadOnlyList<TopicMaterial>> GetOfTopicAsync(Guid topicId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<TopicMaterial>>([.. Items.Where(material => material.TopicId == topicId).OrderBy(material => material.Position)]);

    public Task<IReadOnlyList<TopicMaterial>> GetOfCourseAsync(Guid courseId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<TopicMaterial>>([.. Items.Where(material => material.CourseId == courseId).OrderBy(material => material.Position)]);

    public Task<TopicMaterial?> GetByDocumentAsync(Guid documentId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.FirstOrDefault(material => material.DocumentId == documentId));
}

internal sealed class FakeTopicCreditRepository : InMemoryRepository<TopicCredit>, ITopicCreditRepository
{
    public Task<IReadOnlyList<TopicCredit>> GetOfContractAsync(Guid contractId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<TopicCredit>>([.. Items.Where(credit => credit.ContractId == contractId)]);

    public Task<IReadOnlyList<TopicCredit>> GetOfContractsAsync(IReadOnlyCollection<Guid> contractIds, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<TopicCredit>>([.. Items.Where(credit => contractIds.Contains(credit.ContractId))]);
}

internal sealed class FakeTopicCheckRepository : InMemoryRepository<TopicCheck>, ITopicCheckRepository
{
    public Task<TopicCheck?> GetLatestAsync(Guid contractId, Guid topicId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items
            .Where(check => check.ContractId == contractId && check.TopicId == topicId)
            .OrderByDescending(check => check.StartedAtUtc)
            .FirstOrDefault());
}
