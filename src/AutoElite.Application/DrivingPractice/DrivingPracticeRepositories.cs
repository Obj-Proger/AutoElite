namespace AutoElite.Application.DrivingPractice;

/// <summary>Loads and adds the practice profiles of contracts.</summary>
public interface IPracticeProfileRepository : IRepository<PracticeProfile>
{
    /// <summary>Loads the profile of a contract with the changes of the own instructor.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The profile, or <see langword="null"/> if nothing was set for the contract yet.</returns>
    Task<PracticeProfile?> GetOfContractAsync(Guid contractId, CancellationToken cancellationToken = default);

    /// <summary>Loads the profiles of a student's contracts.</summary>
    /// <param name="studentId">The student.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyList<PracticeProfile>> GetOfStudentAsync(Guid studentId, CancellationToken cancellationToken = default);
}

/// <summary>Loads and adds the typical weeks of instructors.</summary>
public interface ITypicalWeekRepository : IRepository<TypicalWeek>
{
    /// <summary>Loads the typical week of an instructor.</summary>
    /// <param name="instructorId">The instructor.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The week, or <see langword="null"/> if the instructor has none.</returns>
    Task<TypicalWeek?> GetOfInstructorAsync(Guid instructorId, CancellationToken cancellationToken = default);

    /// <summary>Loads the weeks whose windows open by themselves.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyList<TypicalWeek>> GetOpeningAutomaticallyAsync(CancellationToken cancellationToken = default);
}

/// <summary>Loads and adds the entries of the waiting list for driving windows.</summary>
public interface IWaitingListRepository : IRepository<WaitingListEntry>
{
    /// <summary>Loads the open entry of a contract.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The entry, or <see langword="null"/> if the student does not wait.</returns>
    Task<WaitingListEntry?> GetOpenOfContractAsync(Guid contractId, CancellationToken cancellationToken = default);

    /// <summary>Loads every open entry, the earliest to join first.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyList<WaitingListEntry>> GetOpenAsync(CancellationToken cancellationToken = default);
}
