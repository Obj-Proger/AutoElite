namespace AutoElite.Application.Contracts;

/// <summary>The conditions of the contract list; a condition that is <see langword="null"/> does not filter.</summary>
/// <param name="Search">Text to find in the contract number or the student's name or email, case-insensitively.</param>
/// <param name="Status">Only contracts in this status.</param>
/// <param name="CourseId">Only contracts for this course.</param>
/// <param name="BranchId">Only contracts of this branch.</param>
/// <param name="StudentId">Only contracts of this student.</param>
/// <param name="HasDebt">Only contracts with, or only without, an amount still owed.</param>
/// <param name="CuratorId">Only contracts this manager curates: the list «My students».</param>
/// <param name="Stage">Only contracts at this stage of the way to the licence.</param>
/// <param name="MedicalCertificateEndsBy">
/// Only active contracts whose student has a medical certificate that ends by this day, or none at all is not counted.
/// </param>
public sealed record ContractListFilter(
    string? Search,
    ContractStatus? Status,
    Guid? CourseId,
    Guid? BranchId,
    Guid? StudentId,
    bool? HasDebt,
    Guid? CuratorId = null,
    StudentStage? Stage = null,
    DateOnly? MedicalCertificateEndsBy = null);

/// <summary>How many contracts of the list are at each stage, for the chips above the list.</summary>
/// <param name="Total">All the contracts of the list.</param>
/// <param name="ByStage">The contracts at each stage; a stage with none is left out.</param>
/// <param name="MedicalCertificateEnding">The active contracts whose student's medical certificate ends soon or has ended.</param>
public sealed record ContractStageCounts(int Total, IReadOnlyDictionary<StudentStage, int> ByStage, int MedicalCertificateEnding);

/// <summary>A row of the contract list.</summary>
/// <param name="Id">The identifier of the contract.</param>
/// <param name="Number">The contract number.</param>
/// <param name="StudentId">The student.</param>
/// <param name="StudentName">The full name of the student.</param>
/// <param name="CourseId">The course.</param>
/// <param name="CourseName">The name of the course.</param>
/// <param name="Category">The licence category.</param>
/// <param name="Transmission">The gearbox the student trains on.</param>
/// <param name="BranchId">The branch, if any.</param>
/// <param name="BranchName">The name of the branch, if any.</param>
/// <param name="Status">The status.</param>
/// <param name="StartDate">The first day of training.</param>
/// <param name="EndDate">The planned last day of training.</param>
/// <param name="Currency">The ISO 4217 code of the contract currency.</param>
/// <param name="PriceAmount">The agreed price.</param>
/// <param name="PaidAmount">The confirmed payments minus refunds.</param>
/// <param name="DebtAmount">The amount still owed; negative for an overpayment.</param>
/// <param name="CuratorId">The manager who looks after the student under the contract, if any.</param>
/// <param name="CuratorName">The full name of the curator, if any.</param>
/// <param name="Stage">The stage of the way to the licence.</param>
/// <param name="AdmittedOn">The day the student was admitted to the internal exam, if admitted.</param>
/// <param name="CertificateNumber">The number of the certificate of completed training, if issued.</param>
/// <param name="CertificateIssuedOn">The day of the certificate, if issued.</param>
/// <param name="ClosedOn">The day the contract was completed or terminated, if it was.</param>
/// <param name="CompletedPracticeHours">The practice hours driven.</param>
/// <param name="CoursePracticeHours">The practice hours of the course.</param>
/// <param name="MedicalCertificateValidUntil">The last day of the student's medical certificate, if recorded.</param>
/// <param name="StateExamReports">The attempts in the traffic police the student reported and the staff have not confirmed.</param>
public sealed record ContractListItem(
    Guid Id,
    string Number,
    Guid StudentId,
    string StudentName,
    Guid CourseId,
    string CourseName,
    LicenseCategory Category,
    Transmission Transmission,
    Guid? BranchId,
    string? BranchName,
    ContractStatus Status,
    DateOnly StartDate,
    DateOnly EndDate,
    string Currency,
    decimal PriceAmount,
    decimal PaidAmount,
    decimal DebtAmount,
    Guid? CuratorId = null,
    string? CuratorName = null,
    StudentStage Stage = StudentStage.Learning,
    DateOnly? AdmittedOn = null,
    string? CertificateNumber = null,
    DateOnly? CertificateIssuedOn = null,
    DateOnly? ClosedOn = null,
    decimal CompletedPracticeHours = 0m,
    int CoursePracticeHours = 0,
    DateOnly? MedicalCertificateValidUntil = null,
    int StateExamReports = 0);

/// <summary>The card of a contract with the progress of the training (FR-4.2, FR-4.3).</summary>
/// <param name="Id">The identifier of the contract.</param>
/// <param name="Number">The contract number.</param>
/// <param name="StudentId">The student.</param>
/// <param name="StudentName">The full name of the student.</param>
/// <param name="CourseId">The course.</param>
/// <param name="CourseName">The name of the course.</param>
/// <param name="Category">The licence category.</param>
/// <param name="Transmission">The gearbox the student trains on.</param>
/// <param name="BranchId">The branch, if any.</param>
/// <param name="BranchName">The name of the branch, if any.</param>
/// <param name="Status">The status.</param>
/// <param name="StartDate">The first day of training.</param>
/// <param name="EndDate">The planned last day of training.</param>
/// <param name="ClosedOn">The day the contract was completed or terminated, if it is closed.</param>
/// <param name="TerminationReason">The reason of the termination, if it was terminated.</param>
/// <param name="Currency">The ISO 4217 code of the contract currency.</param>
/// <param name="PriceAmount">The agreed price.</param>
/// <param name="PaidAmount">The confirmed payments minus refunds.</param>
/// <param name="DebtAmount">The amount still owed; negative for an overpayment.</param>
/// <param name="CompletedPracticeHours">The driving hours completed so far.</param>
/// <param name="CoursePracticeHours">The driving hours of the course.</param>
/// <param name="AttendedTheoryLessons">The theory lessons attended.</param>
/// <param name="QualityScore">The training quality score, if any lesson was graded.</param>
/// <param name="CreatedAtUtc">When the contract was drawn up.</param>
/// <param name="Curator">The manager who looks after the student under the contract, if any.</param>
public sealed record ContractDetails(
    Guid Id,
    string Number,
    Guid StudentId,
    string StudentName,
    Guid CourseId,
    string CourseName,
    LicenseCategory Category,
    Transmission Transmission,
    Guid? BranchId,
    string? BranchName,
    ContractStatus Status,
    DateOnly StartDate,
    DateOnly EndDate,
    DateOnly? ClosedOn,
    string? TerminationReason,
    string Currency,
    decimal PriceAmount,
    decimal PaidAmount,
    decimal DebtAmount,
    decimal CompletedPracticeHours,
    int CoursePracticeHours,
    int AttendedTheoryLessons,
    decimal? QualityScore,
    DateTime CreatedAtUtc,
    ContractCurator? Curator = null);

/// <summary>
/// The curator of a contract: the manager who looks after the student, and to whom the student writes in the office
/// chat.
/// </summary>
/// <param name="Id">The manager.</param>
/// <param name="FullName">The full name of the manager.</param>
/// <param name="BranchName">The branch the manager works for, if not the whole school.</param>
/// <param name="Phone">The work phone of the manager, if known.</param>
/// <param name="AssignedAtUtc">Since when the manager is the curator.</param>
public sealed record ContractCurator(Guid Id, string FullName, string? BranchName, string? Phone, DateTime? AssignedAtUtc);
