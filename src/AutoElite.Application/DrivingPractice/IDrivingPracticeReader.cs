namespace AutoElite.Application.DrivingPractice;

/// <summary>Reads the facts the rules of driving practice are decided on, and the lists of its pages.</summary>
public interface IDrivingPracticeReader
{
    /// <summary>Reads the lessons of a student that are booked or were given, in every contract.</summary>
    /// <param name="studentId">The student.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyList<StudentLessonTime>> GetLessonsAsync(Guid studentId, CancellationToken cancellationToken = default);

    /// <summary>Determines whether an instructor has a free window that the contract could book.</summary>
    /// <param name="instructorId">The instructor.</param>
    /// <param name="contract">The contract: its licence category, gearbox and student decide which windows count.</param>
    /// <param name="fromUtc">Only windows that start later than this UTC time, normally now.</param>
    /// <param name="toUtc">Only windows that start earlier than this UTC time.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<bool> HasFreeWindowAsync(
        Guid instructorId, Contract contract, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads when the instructor or the vehicle is busy with driving lessons, and when the instructor teaches theory.
    /// Windows the instructor withdrew are included and marked.
    /// </summary>
    /// <param name="instructorId">The instructor.</param>
    /// <param name="vehicleId">The vehicle.</param>
    /// <param name="fromUtc">The start of the time to read.</param>
    /// <param name="toUtc">The end of the time to read.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyList<TakenTime>> GetTakenTimesAsync(
        Guid instructorId, Guid vehicleId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default);

    /// <summary>Reads the active driving instructors of a branch with what they drive and their free windows.</summary>
    /// <param name="branchId">The branch; <see langword="null"/> for the whole school.</param>
    /// <param name="category">The licence category of the student.</param>
    /// <param name="transmission">The gearbox of the student.</param>
    /// <param name="fromUtc">Only windows that start later than this UTC time.</param>
    /// <param name="toUtc">Only windows that start earlier than this UTC time.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyList<InstructorOption>> GetInstructorOptionsAsync(
        Guid? branchId,
        LicenseCategory category,
        Transmission transmission,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default);

    /// <summary>Reads the students of an instructor, or the students of the branch who have no own instructor.</summary>
    /// <param name="instructorId">The own instructor; <see langword="null"/> for the students who have none.</param>
    /// <param name="scope">The branches to read.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyList<PracticeStudentItem>> GetStudentsAsync(
        Guid? instructorId, DataScope scope, DateTime utcNow, CancellationToken cancellationToken = default);

    /// <summary>Reads who and what the office schedule shows as columns: instructors and vehicles.</summary>
    /// <param name="scope">The branches to read.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<ScheduleColumns> GetScheduleColumnsAsync(DataScope scope, CancellationToken cancellationToken = default);

    /// <summary>Reads the names and photos of users.</summary>
    /// <param name="userIds">The users.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyDictionary<Guid, PersonItem>> GetPeopleAsync(
        IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken = default);

    /// <summary>Determines whether an instructor teaches or taught the contract: a lesson with them is booked or was given.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="instructorId">The instructor.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<bool> HasTaughtAsync(Guid contractId, Guid instructorId, CancellationToken cancellationToken = default);
}

/// <summary>A driving lesson of a student that is booked or was given.</summary>
/// <param name="ContractId">The contract it is booked for.</param>
/// <param name="StartUtc">The start.</param>
/// <param name="EndUtc">The end.</param>
/// <param name="IsActive">Whether the lesson is booked and its outcome is not recorded yet.</param>
public sealed record StudentLessonTime(Guid ContractId, DateTime StartUtc, DateTime EndUtc, bool IsActive)
{
    /// <summary>Gets the length of the lesson in hours.</summary>
    public decimal Hours => decimal.Round((decimal)(EndUtc - StartUtc).TotalHours, 2, MidpointRounding.AwayFromZero);
}
