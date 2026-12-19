namespace AutoElite.Application.StudentPaths;

/// <summary>Reads the facts of a student's training that the way to the licence is worked out from.</summary>
public interface IStudentPathReader
{
    /// <summary>Reads the facts of a contract that are kept outside it.</summary>
    /// <param name="contract">The contract.</param>
    /// <param name="timeZone">The time zone the days of exams are read in.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<StudentPathRecords> ReadAsync(Contract contract, TimeZoneInfo timeZone, DateTime utcNow, CancellationToken cancellationToken = default);

    /// <summary>Counts the results of a part of the internal exam a contract has in other exams.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="kind">The part of the exam.</param>
    /// <param name="exceptExamId">The exam not to count, whose result is being recorded.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<int> CountOtherExamResultsAsync(Guid contractId, ExamKind kind, Guid exceptExamId, CancellationToken cancellationToken = default);

    /// <summary>Suggests the number of the next certificate: the greatest number in digits issued so far, plus one.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<string> SuggestCertificateNumberAsync(CancellationToken cancellationToken = default);

    /// <summary>Tells whether another contract has a certificate with the number, ignoring case.</summary>
    /// <param name="number">The trimmed number.</param>
    /// <param name="exceptContractId">The contract the number is for.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<bool> CertificateNumberTakenAsync(string number, Guid exceptContractId, CancellationToken cancellationToken = default);

    /// <summary>Reads the identifiers of the contracts whose stage may still change: active, or completed before the licence.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyList<Guid>> GetOpenContractIdsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads the students with an active contract whose medical certificate ends by a day and who were not reminded
    /// since the reminder window began.
    /// </summary>
    /// <param name="endsBy">The last day of the certificates to find.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyList<Guid>> GetStudentsWithMedicalCertificateEndingAsync(DateOnly endsBy, CancellationToken cancellationToken = default);
}

/// <summary>The facts of a contract that are kept outside it.</summary>
/// <param name="TheoryLessonsPlanned">The lessons of the current group since the enrollment that are not cancelled.</param>
/// <param name="TheoryLessonsAttended">Of those, the lessons the student attended.</param>
/// <param name="TheoryLessonsHeld">Of those, the lessons already held.</param>
/// <param name="PracticeHoursRequired">The practice hours of the course.</param>
/// <param name="PracticeHoursBooked">The hours of driving lessons booked ahead.</param>
/// <param name="RecentPracticeTests">Whether each finished practice test was passed, the newest first, at most ten.</param>
/// <param name="MedicalCertificate">The student's medical certificate, if recorded.</param>
/// <param name="InternalResults">The results of the internal exam, oldest first.</param>
/// <param name="StateAttempts">The confirmed attempts at the exam in the traffic police.</param>
/// <param name="TheoryInHours">
/// Whether the theory is counted in academic hours of the curriculum, attended or counted another way, rather than in
/// lessons of the current group.
/// </param>
public sealed record StudentPathRecords(
    int TheoryLessonsPlanned,
    int TheoryLessonsAttended,
    int TheoryLessonsHeld,
    int PracticeHoursRequired,
    decimal PracticeHoursBooked,
    IReadOnlyList<bool> RecentPracticeTests,
    MedicalCertificate? MedicalCertificate,
    IReadOnlyList<InternalExamRecord> InternalResults,
    IReadOnlyList<StateExamFact> StateAttempts,
    bool TheoryInHours = false);

/// <summary>A result of a part of the internal exam.</summary>
/// <param name="ExamId">The exam.</param>
/// <param name="Kind">The part.</param>
/// <param name="Date">The day of the exam.</param>
/// <param name="Passed">Whether the student passed.</param>
/// <param name="Score">The score, if any.</param>
public sealed record InternalExamRecord(Guid ExamId, ExamKind Kind, DateOnly Date, bool Passed, int? Score);
