namespace AutoElite.Application.StudentPaths;

/// <summary>A student's way to the licence on a contract, as the card of the student and the student's own page show it.</summary>
/// <param name="ContractId">The contract.</param>
/// <param name="StudentId">The student.</param>
/// <param name="ContractNumber">The number of the contract.</param>
/// <param name="Status">The status of the contract.</param>
/// <param name="Stage">The stage worked out now.</param>
/// <param name="Steps">Every stage but the termination, with the day it was reached, if it was.</param>
/// <param name="Admission">The admission to the internal exam.</param>
/// <param name="InternalExam">The results of the internal exam and the retakes.</param>
/// <param name="StateExam">The exam in the traffic police.</param>
/// <param name="MedicalCertificate">The student's medical certificate, if recorded.</param>
/// <param name="Certificate">The certificate of completed training, if issued.</param>
/// <param name="Rules">The school's rules the way follows.</param>
public sealed record StudentPathDetails(
    Guid ContractId,
    Guid StudentId,
    string ContractNumber,
    ContractStatus Status,
    StudentStage Stage,
    IReadOnlyList<StudentPathStep> Steps,
    AdmissionDetails Admission,
    InternalExamDetails InternalExam,
    StateExamPathDetails StateExam,
    MedicalCertificateDetails? MedicalCertificate,
    CertificateDetails? Certificate,
    StudentPathRulesDetails Rules);

/// <summary>A stage of the way and the day it was reached.</summary>
/// <param name="Stage">The stage.</param>
/// <param name="ReachedOn">The day it was reached, or <see langword="null"/> if not yet.</param>
public sealed record StudentPathStep(StudentStage Stage, DateOnly? ReachedOn);

/// <summary>The admission to the internal exam.</summary>
/// <param name="IsAdmitted">Whether the student is admitted, by the conditions or by hand.</param>
/// <param name="MeetsConditions">Whether every condition the school switched on is met.</param>
/// <param name="Checks">Each condition the school switched on.</param>
/// <param name="TheoryLessonsHeld">The group's lessons already held, of those counted, or the hours due so far.</param>
/// <param name="PracticeHoursBooked">The hours of driving booked ahead.</param>
/// <param name="OverdueDays">How many days the oldest overdue part is late.</param>
/// <param name="OverdueCurrency">The currency of the amount overdue.</param>
/// <param name="Manual">The admission by hand, if given.</param>
/// <param name="TheoryInHours">Whether the theory is counted in academic hours rather than in lessons.</param>
public sealed record AdmissionDetails(
    bool IsAdmitted,
    bool MeetsConditions,
    IReadOnlyList<AdmissionCheck> Checks,
    int TheoryLessonsHeld,
    decimal PracticeHoursBooked,
    int OverdueDays,
    string OverdueCurrency,
    ManualAdmissionDetails? Manual,
    bool TheoryInHours = false);

/// <summary>An admission by hand.</summary>
/// <param name="Reason">Why the student was admitted.</param>
/// <param name="AdmittedByName">Who admitted the student, if the user still exists.</param>
/// <param name="AdmittedAtUtc">When, in UTC.</param>
public sealed record ManualAdmissionDetails(string Reason, string? AdmittedByName, DateTime AdmittedAtUtc);

/// <summary>The internal exam of a contract.</summary>
/// <param name="TheoryPassedOn">The day the theory part was passed, if it was.</param>
/// <param name="PracticePassedOn">The day the driving part was passed, if it was.</param>
/// <param name="Results">The results, oldest first.</param>
public sealed record InternalExamDetails(DateOnly? TheoryPassedOn, DateOnly? PracticePassedOn, IReadOnlyList<InternalExamAttempt> Results);

/// <summary>A result of a part of the internal exam.</summary>
/// <param name="ExamId">The exam.</param>
/// <param name="Kind">The part.</param>
/// <param name="Date">The day.</param>
/// <param name="Passed">Whether the student passed.</param>
/// <param name="Score">The score, if any.</param>
/// <param name="Number">The number of the attempt at this part, from 1.</param>
/// <param name="IsPaidRetake">Whether the attempt is a retake beyond the free ones, by the school's current rules.</param>
public sealed record InternalExamAttempt(Guid ExamId, ExamKind Kind, DateOnly Date, bool Passed, int? Score, int Number, bool IsPaidRetake);

/// <summary>The exam in the traffic police.</summary>
/// <param name="Progress">The progress and the hints by the rules.</param>
/// <param name="Attempts">Every attempt, confirmed or waiting, in the order of their days.</param>
public sealed record StateExamPathDetails(StateExamProgress Progress, IReadOnlyList<StateExamAttemptItem> Attempts);

/// <summary>An attempt at the exam in the traffic police.</summary>
/// <param name="Id">The attempt.</param>
/// <param name="Part">The part.</param>
/// <param name="Outcome">The outcome, or that it is booked.</param>
/// <param name="TakenOn">The day.</param>
/// <param name="TakenAt">The time, if known.</param>
/// <param name="Score">Penalty points of driving or mistakes of theory, if known.</param>
/// <param name="Office">The office of the traffic police, if given.</param>
/// <param name="Number">The number of the attempt at this part, from 1, counting the taken ones; a booked one has the next number.</param>
/// <param name="ReportedByStudent">Whether the student reported it.</param>
/// <param name="IsConfirmed">Whether it counts.</param>
/// <param name="ConfirmedByName">Who confirmed the student's report, if anyone.</param>
public sealed record StateExamAttemptItem(
    Guid Id,
    ExamKind Part,
    StateExamOutcome Outcome,
    DateOnly TakenOn,
    TimeOnly? TakenAt,
    int? Score,
    string? Office,
    int Number,
    bool ReportedByStudent,
    bool IsConfirmed,
    string? ConfirmedByName);

/// <summary>A student's medical certificate.</summary>
/// <param name="Number">The number.</param>
/// <param name="Categories">The licence categories, if given.</param>
/// <param name="IssuedOn">The day of issue.</param>
/// <param name="ValidUntil">The last valid day.</param>
/// <param name="DocumentId">The scan, if attached.</param>
/// <param name="DaysLeft">Days from today to the last valid day; negative once it has ended.</param>
public sealed record MedicalCertificateDetails(
    string Number, string? Categories, DateOnly IssuedOn, DateOnly ValidUntil, Guid? DocumentId, int DaysLeft);

/// <summary>The certificate of completed training.</summary>
/// <param name="Number">The number.</param>
/// <param name="IssuedOn">The day of issue.</param>
/// <param name="IssuedByName">Who issued it, if the user still exists.</param>
public sealed record CertificateDetails(string Number, DateOnly IssuedOn, string? IssuedByName);

/// <summary>The school's rules that the way follows, for hints.</summary>
/// <param name="NotAdmittedPolicy">What happens to a student not admitted.</param>
/// <param name="FreeExamRetakes">Free retakes of each part of the internal exam.</param>
/// <param name="ContractCompletion">When the contract is completed.</param>
/// <param name="StudentsMayReportStateExam">Whether the student may report attempts in the traffic police.</param>
/// <param name="StateExam">The rules of the exam in the traffic police.</param>
/// <param name="MedicalCertificateReminderDays">Days before the medical certificate ends that a reminder comes; 0 is off.</param>
/// <param name="SuggestedCertificateNumber">The number to suggest for the certificate, while none is issued.</param>
public sealed record StudentPathRulesDetails(
    NotAdmittedPolicy NotAdmittedPolicy,
    int FreeExamRetakes,
    ContractCompletionMode ContractCompletion,
    bool StudentsMayReportStateExam,
    StateExamRules StateExam,
    int MedicalCertificateReminderDays,
    string? SuggestedCertificateNumber);
