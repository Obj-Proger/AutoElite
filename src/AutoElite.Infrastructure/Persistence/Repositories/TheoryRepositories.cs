using AutoElite.Application.Theory;
using AutoElite.Infrastructure.Persistence.Queries;

namespace AutoElite.Infrastructure.Persistence.Repositories;

/// <summary>EF Core implementation of <see cref="IClassroomRepository"/>.</summary>
internal sealed class ClassroomRepository(AutoEliteDbContext dbContext) : Repository<Classroom>(dbContext), IClassroomRepository
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<Classroom>> GetAllAsync(Guid? branchId, CancellationToken cancellationToken = default) =>
        await Aggregates
            .Where(classroom => branchId == null || classroom.BranchId == branchId)
            .OrderBy(classroom => classroom.Name)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    /// <remarks>Names that differ only in case are the same name.</remarks>
    public Task<bool> NameTakenAsync(Guid branchId, string name, Guid? exceptId, CancellationToken cancellationToken = default)
    {
        var pattern = QueryExtensions.ExactPattern(name);

        return Aggregates.AnyAsync(
            classroom => classroom.BranchId == branchId
                && EF.Functions.ILike(classroom.Name, pattern, QueryExtensions.LikeEscape)
                && classroom.Id != exceptId,
            cancellationToken);
    }
}

/// <summary>EF Core implementation of <see cref="INonWorkingDayRepository"/>.</summary>
internal sealed class NonWorkingDayRepository(AutoEliteDbContext dbContext)
    : Repository<NonWorkingDay>(dbContext), INonWorkingDayRepository
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<NonWorkingDay>> GetAsync(DateOnly? from, DateOnly? to, CancellationToken cancellationToken = default) =>
        await Aggregates
            .Where(day => (from == null || day.EndDate >= from) && (to == null || day.StartDate <= to))
            .OrderBy(day => day.StartDate)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public void Remove(NonWorkingDay day) => Aggregates.Remove(day);
}

/// <summary>EF Core implementation of <see cref="ITopicMaterialRepository"/>.</summary>
internal sealed class TopicMaterialRepository(AutoEliteDbContext dbContext)
    : Repository<TopicMaterial>(dbContext), ITopicMaterialRepository
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<TopicMaterial>> GetOfTopicAsync(Guid topicId, CancellationToken cancellationToken = default) =>
        await Aggregates
            .Where(material => material.TopicId == topicId)
            .OrderBy(material => material.Position)
            .ThenBy(material => material.Id)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<TopicMaterial>> GetOfCourseAsync(Guid courseId, CancellationToken cancellationToken = default) =>
        await Aggregates
            .Where(material => material.CourseId == courseId)
            .OrderBy(material => material.TopicId)
            .ThenBy(material => material.Position)
            .ThenBy(material => material.Id)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public Task<TopicMaterial?> GetByDocumentAsync(Guid documentId, CancellationToken cancellationToken = default) =>
        Aggregates.FirstOrDefaultAsync(material => material.DocumentId == documentId, cancellationToken);

    /// <inheritdoc />
    public void Remove(TopicMaterial material) => Aggregates.Remove(material);
}

/// <summary>EF Core implementation of <see cref="ITopicCreditRepository"/>.</summary>
internal sealed class TopicCreditRepository(AutoEliteDbContext dbContext)
    : Repository<TopicCredit>(dbContext), ITopicCreditRepository
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<TopicCredit>> GetOfContractAsync(Guid contractId, CancellationToken cancellationToken = default) =>
        await Aggregates.Where(credit => credit.ContractId == contractId).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<TopicCredit>> GetOfContractsAsync(
        IReadOnlyCollection<Guid> contractIds, CancellationToken cancellationToken = default) =>
        await Aggregates.Where(credit => contractIds.Contains(credit.ContractId)).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public void Remove(TopicCredit credit) => Aggregates.Remove(credit);
}

/// <summary>EF Core implementation of <see cref="ITopicCheckRepository"/>.</summary>
internal sealed class TopicCheckRepository(AutoEliteDbContext dbContext) : Repository<TopicCheck>(dbContext), ITopicCheckRepository
{
    /// <inheritdoc />
    public Task<TopicCheck?> GetLatestAsync(Guid contractId, Guid topicId, CancellationToken cancellationToken = default) =>
        Aggregates
            .Where(check => check.ContractId == contractId && check.TopicId == topicId)
            .OrderByDescending(check => check.StartedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
}
