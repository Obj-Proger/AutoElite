namespace AutoElite.Application.StudyGroups;

/// <summary>Loads and adds study groups for commands; a loaded group includes its enrollments.</summary>
public interface IStudyGroupRepository : IRepository<StudyGroup>
{
    /// <summary>Loads the groups in which the contract is a current member.</summary>
    /// <param name="contractId">The identifier of the contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyList<StudyGroup>> GetWithCurrentMemberAsync(Guid contractId, CancellationToken cancellationToken = default);

    /// <summary>Gets the active groups of a course, with their members and the topics opened early.</summary>
    /// <param name="courseId">The course.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The groups.</returns>
    Task<IReadOnlyList<StudyGroup>> GetActiveOfCourseAsync(Guid courseId, CancellationToken cancellationToken = default);

    /// <summary>Gets the groups some contracts were ever members of, with their members and the topics opened early.</summary>
    /// <param name="contractIds">The contracts.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The groups.</returns>
    Task<IReadOnlyList<StudyGroup>> GetOfContractsAsync(
        IReadOnlyCollection<Guid> contractIds, CancellationToken cancellationToken = default);
}
