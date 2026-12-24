using AutoElite.Domain.Enums;
using AutoElite.Domain.Policies;

namespace AutoElite.Domain.Entities;

/// <summary>
/// The settings of the way from learning to the licence: admission to the internal exam, its retakes, the medical
/// certificate, the completion of the contract and the rules of the exam in the traffic police.
/// </summary>
public sealed partial class SchoolSettings
{
    /// <summary>The default number of free retakes of each part of the internal exam.</summary>
    public const int DefaultFreeExamRetakes = 1;

    /// <summary>The most free retakes of each part of the internal exam.</summary>
    public const int MaxFreeExamRetakes = 10;

    /// <summary>The default number of days before the medical certificate ends that a reminder comes.</summary>
    public const int DefaultMedicalCertificateReminderDays = 30;

    /// <summary>The most days before the medical certificate ends that a reminder can come.</summary>
    public const int MaxMedicalCertificateReminderDays = 90;

    /// <summary>How long a theory exam lasts unless the school chooses otherwise, in minutes.</summary>
    public const int DefaultTheoryExamMinutes = 60;

    /// <summary>How long a practice exam lasts unless the school chooses otherwise, in minutes.</summary>
    public const int DefaultPracticeExamMinutes = 120;

    /// <summary>Gets how long a new theory exam lasts, in minutes.</summary>
    public int TheoryExamMinutes { get; private set; } = DefaultTheoryExamMinutes;

    /// <summary>Gets how long a new practice exam lasts, in minutes.</summary>
    public int PracticeExamMinutes { get; private set; } = DefaultPracticeExamMinutes;

    /// <summary>Gets a value indicating whether admission needs a share of the group's theory lessons attended.</summary>
    public bool AdmissionRequiresTheory { get; private set; } = AdmissionRules.Default.RequireTheory;

    /// <summary>Gets the share of the group's theory lessons to attend for admission, in percent.</summary>
    public int AdmissionTheoryPercent { get; private set; } = AdmissionRules.Default.TheoryPercent;

    /// <summary>Gets a value indicating whether admission needs all the practice hours of the course driven.</summary>
    public bool AdmissionRequiresPracticeHours { get; private set; } = AdmissionRules.Default.RequirePracticeHours;

    /// <summary>Gets a value indicating whether admission needs no overdue part of the payment schedule.</summary>
    public bool AdmissionRequiresNoDebt { get; private set; } = AdmissionRules.Default.RequireNoDebt;

    /// <summary>Gets a value indicating whether admission needs the last practice tests passed.</summary>
    public bool AdmissionRequiresTests { get; private set; } = AdmissionRules.Default.RequireTests;

    /// <summary>Gets how many of the last practice tests must be passed for admission.</summary>
    public int AdmissionTestCount { get; private set; } = AdmissionRules.Default.TestCount;

    /// <summary>Gets a value indicating whether admission needs a valid medical certificate.</summary>
    public bool AdmissionRequiresMedicalCertificate { get; private set; } = AdmissionRules.Default.RequireMedicalCertificate;

    /// <summary>Gets what happens when a student who is not admitted comes to the internal exam.</summary>
    public NotAdmittedPolicy NotAdmittedPolicy { get; private set; } = NotAdmittedPolicy.Block;

    /// <summary>Gets how many retakes of each part of the internal exam are free.</summary>
    public int FreeExamRetakes { get; private set; } = DefaultFreeExamRetakes;

    /// <summary>
    /// Gets the additional service added to the contract for a retake beyond the free ones, or <see langword="null"/>
    /// if retakes are not charged.
    /// </summary>
    public Guid? ExamRetakeServiceId { get; private set; }

    /// <summary>Gets how many days before the medical certificate ends the student and the curator are reminded; 0 is off.</summary>
    public int MedicalCertificateReminderDays { get; private set; } = DefaultMedicalCertificateReminderDays;

    /// <summary>Gets when a contract is completed after successful training.</summary>
    public ContractCompletionMode ContractCompletion { get; private set; } = ContractCompletionMode.OnCertificate;

    /// <summary>Gets a value indicating whether students may report their attempts at the exam in the traffic police.</summary>
    public bool StudentsMayReportStateExam { get; private set; } = true;

    /// <summary>Gets how many days after a failure in the traffic police the next attempt may be taken.</summary>
    public int StateExamRetakeDays { get; private set; } = StateExamRules.Default.RetakeDays;

    /// <summary>Gets after how many failures of a part in a row the long wait applies.</summary>
    public int StateExamLongRetakeAfterFailures { get; private set; } = StateExamRules.Default.LongRetakeAfterFailures;

    /// <summary>Gets how many months the long wait lasts.</summary>
    public int StateExamLongRetakeMonths { get; private set; } = StateExamRules.Default.LongRetakeMonths;

    /// <summary>Gets for how many months a passed theory part counts for the driving part.</summary>
    public int StateExamTheoryValidMonths { get; private set; } = StateExamRules.Default.TheoryValidMonths;

    /// <summary>Gets the conditions of admission to the internal exam.</summary>
    public AdmissionRules AdmissionRules => new(
        AdmissionRequiresTheory,
        AdmissionTheoryPercent,
        AdmissionRequiresPracticeHours,
        AdmissionRequiresNoDebt,
        AdmissionRequiresTests,
        AdmissionTestCount,
        AdmissionRequiresMedicalCertificate);

    /// <summary>Gets the rules of the exam in the traffic police.</summary>
    public StateExamRules StateExamRules => new(
        StateExamRetakeDays, StateExamLongRetakeAfterFailures, StateExamLongRetakeMonths, StateExamTheoryValidMonths);

    /// <summary>Gets how long a new exam of a kind lasts, in minutes.</summary>
    /// <param name="kind">Theory or practice.</param>
    public int MinutesOf(ExamKind kind) => kind == ExamKind.Practice ? PracticeExamMinutes : TheoryExamMinutes;

    /// <summary>Changes how long new exams last; exams already scheduled keep their duration.</summary>
    /// <param name="theoryMinutes">The duration of a theory exam, in minutes.</param>
    /// <param name="practiceMinutes">The duration of a practice exam, in minutes.</param>
    /// <returns>A failure if a duration is outside the allowed range.</returns>
    public Result UpdateExamDurations(int theoryMinutes, int practiceMinutes)
    {
        if (!Exam.IsDuration(theoryMinutes) || !Exam.IsDuration(practiceMinutes))
            return Result.Failure(DomainErrors.Exam.DurationOutOfRange);

        TheoryExamMinutes = theoryMinutes;
        PracticeExamMinutes = practiceMinutes;

        return Result.Success();
    }

    /// <summary>Replaces the settings of admission, exams, the medical certificate and the completion of the contract.</summary>
    /// <param name="admission">The conditions of admission to the internal exam.</param>
    /// <param name="notAdmittedPolicy">What happens when a student who is not admitted comes to the internal exam.</param>
    /// <param name="freeExamRetakes">How many retakes of each part are free, from 0 to <see cref="MaxFreeExamRetakes"/>.</param>
    /// <param name="examRetakeServiceId">
    /// The service charged for a paid retake, or <see langword="null"/> not to charge. The caller checks that it exists
    /// and is not hidden.
    /// </param>
    /// <param name="medicalCertificateReminderDays">
    /// Days before the medical certificate ends to remind, from 0 (off) to <see cref="MaxMedicalCertificateReminderDays"/>.
    /// </param>
    /// <param name="contractCompletion">When a contract is completed.</param>
    /// <param name="studentsMayReportStateExam">Whether students may report their attempts in the traffic police.</param>
    /// <param name="stateExam">The rules of the exam in the traffic police.</param>
    /// <returns>A failure if a value is out of range or not defined.</returns>
    public Result UpdateExams(
        AdmissionRules admission,
        NotAdmittedPolicy notAdmittedPolicy,
        int freeExamRetakes,
        Guid? examRetakeServiceId,
        int medicalCertificateReminderDays,
        ContractCompletionMode contractCompletion,
        bool studentsMayReportStateExam,
        StateExamRules stateExam)
    {
        ArgumentNullException.ThrowIfNull(admission);
        ArgumentNullException.ThrowIfNull(stateExam);

        if (!admission.IsValid())
            return Result.Failure(DomainErrors.SchoolSettings.AdmissionOutOfRange);

        var policyResult = Guard.DefinedEnum(notAdmittedPolicy, DomainErrors.SchoolSettings.NotAdmittedPolicyNotDefined);
        if (policyResult.IsFailure)
            return Result.Failure(policyResult.Error);

        if (freeExamRetakes is < 0 or > MaxFreeExamRetakes)
            return Result.Failure(DomainErrors.SchoolSettings.FreeExamRetakesOutOfRange);

        if (examRetakeServiceId == Guid.Empty)
            return Result.Failure(DomainErrors.SchoolSettings.ExamRetakeServiceIdEmpty);

        if (medicalCertificateReminderDays is < 0 or > MaxMedicalCertificateReminderDays)
            return Result.Failure(DomainErrors.SchoolSettings.MedicalCertificateReminderOutOfRange);

        var completionResult = Guard.DefinedEnum(contractCompletion, DomainErrors.SchoolSettings.ContractCompletionNotDefined);
        if (completionResult.IsFailure)
            return Result.Failure(completionResult.Error);

        if (!stateExam.IsValid())
            return Result.Failure(DomainErrors.SchoolSettings.StateExamRulesOutOfRange);

        AdmissionRequiresTheory = admission.RequireTheory;
        AdmissionTheoryPercent = admission.TheoryPercent;
        AdmissionRequiresPracticeHours = admission.RequirePracticeHours;
        AdmissionRequiresNoDebt = admission.RequireNoDebt;
        AdmissionRequiresTests = admission.RequireTests;
        AdmissionTestCount = admission.TestCount;
        AdmissionRequiresMedicalCertificate = admission.RequireMedicalCertificate;
        NotAdmittedPolicy = notAdmittedPolicy;
        FreeExamRetakes = freeExamRetakes;
        ExamRetakeServiceId = examRetakeServiceId;
        MedicalCertificateReminderDays = medicalCertificateReminderDays;
        ContractCompletion = contractCompletion;
        StudentsMayReportStateExam = studentsMayReportStateExam;
        StateExamRetakeDays = stateExam.RetakeDays;
        StateExamLongRetakeAfterFailures = stateExam.LongRetakeAfterFailures;
        StateExamLongRetakeMonths = stateExam.LongRetakeMonths;
        StateExamTheoryValidMonths = stateExam.TheoryValidMonths;

        return Result.Success();
    }
}
