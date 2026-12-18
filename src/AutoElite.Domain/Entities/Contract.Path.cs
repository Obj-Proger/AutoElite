using AutoElite.Domain.Enums;
using AutoElite.Domain.Events;

namespace AutoElite.Domain.Entities;

/// <summary>
/// The student's way from learning to the licence on the contract: the stage, admission to the internal exam, by the
/// school's conditions or by hand, and the certificate of completed training.
/// </summary>
/// <remarks>
/// The stage is worked out by <see cref="Policies.StudentPathPolicy"/> from the facts of the training and stored, so
/// that the list of students can filter and count by it.
/// </remarks>
public sealed partial class Contract
{
    /// <summary>The longest number of the certificate of completed training.</summary>
    public const int MaxCertificateNumberLength = 50;

    /// <summary>The longest reason of admission by hand.</summary>
    public const int MaxAdmissionReasonLength = 1000;

    /// <summary>Gets the stage of the student's way to the licence, as last worked out.</summary>
    public StudentStage Stage { get; private set; } = StudentStage.Learning;

    /// <summary>
    /// Gets the day the student was first found admitted to the internal exam, or <see langword="null"/> while not
    /// admitted.
    /// </summary>
    public DateOnly? AdmittedOn { get; private set; }

    /// <summary>Gets why the student was admitted to the internal exam by hand, or <see langword="null"/> if not.</summary>
    public string? ManualAdmissionReason { get; private set; }

    /// <summary>Gets who admitted the student by hand, or <see langword="null"/> if nobody did.</summary>
    public Guid? ManuallyAdmittedBy { get; private set; }

    /// <summary>Gets when the student was admitted by hand, in UTC, or <see langword="null"/> if not.</summary>
    public DateTime? ManuallyAdmittedAtUtc { get; private set; }

    /// <summary>Gets a value indicating whether the student was admitted to the internal exam by hand.</summary>
    public bool IsManuallyAdmitted => ManuallyAdmittedAtUtc is not null;

    /// <summary>Gets the number of the certificate of completed training, or <see langword="null"/> before it is issued.</summary>
    public string? CertificateNumber { get; private set; }

    /// <summary>Gets the day the certificate was issued, or <see langword="null"/> before it is issued.</summary>
    public DateOnly? CertificateIssuedOn { get; private set; }

    /// <summary>Gets who issued the certificate, or <see langword="null"/> before it is issued.</summary>
    public Guid? CertificateIssuedBy { get; private set; }

    /// <summary>Gets a value indicating whether the certificate of completed training has been issued.</summary>
    public bool HasCertificate => CertificateIssuedOn is not null;

    /// <summary>
    /// Admits the student to the internal exam by hand, whatever the school's conditions; the admission lasts until the
    /// internal exam is passed and keeps who gave it and why.
    /// </summary>
    /// <param name="reason">Why the student is admitted. Required.</param>
    /// <param name="admittedBy">The user admitting the student.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>A failure if the contract is not active, the student is already admitted by hand, or the reason is not valid.</returns>
    public Result AdmitManually(string? reason, Guid admittedBy, DateTime utcNow)
    {
        if (Status != ContractStatus.Active)
            return Result.Failure(DomainErrors.Contract.NotActive);

        if (IsManuallyAdmitted)
            return Result.Failure(DomainErrors.Contract.AlreadyAdmittedManually);

        var byResult = Guard.NotEmpty(admittedBy, DomainErrors.Contract.UserIdEmpty);
        if (byResult.IsFailure)
            return Result.Failure(byResult.Error);

        var reasonResult = Guard.RequiredText(
            reason, MaxAdmissionReasonLength, DomainErrors.Contract.AdmissionReasonEmpty, DomainErrors.Contract.AdmissionReasonTooLong);
        if (reasonResult.IsFailure)
            return Result.Failure(reasonResult.Error);

        ManualAdmissionReason = reasonResult.Value;
        ManuallyAdmittedBy = admittedBy;
        ManuallyAdmittedAtUtc = utcNow;

        return Result.Success();
    }

    /// <summary>Takes back an admission given by hand by mistake.</summary>
    /// <returns>A failure if the contract is not active or the student was not admitted by hand.</returns>
    public Result RevokeManualAdmission()
    {
        if (Status != ContractStatus.Active)
            return Result.Failure(DomainErrors.Contract.NotActive);

        if (!IsManuallyAdmitted)
            return Result.Failure(DomainErrors.Contract.NotAdmittedManually);

        ManualAdmissionReason = null;
        ManuallyAdmittedBy = null;
        ManuallyAdmittedAtUtc = null;

        return Result.Success();
    }

    /// <summary>
    /// Issues the certificate of completed training. When the school completes contracts on the certificate, an active
    /// contract is completed on the day of issue as well, which needs the debt paid.
    /// </summary>
    /// <param name="number">The number of the certificate. Required; the caller checks it is unique in the school.</param>
    /// <param name="issuedOn">The day of issue; not before the start and not after the current day.</param>
    /// <param name="internalExamPassed">Whether the student passed both parts of the internal exam.</param>
    /// <param name="completion">When the school completes contracts.</param>
    /// <param name="issuedBy">The user issuing the certificate.</param>
    /// <param name="today">The current day of the school.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>
    /// A failure if the contract is terminated, the certificate is already issued, the internal exam is not passed, the
    /// number or the day is not valid, or the contract is to be completed and a debt remains.
    /// </returns>
    public Result IssueCertificate(
        string? number,
        DateOnly issuedOn,
        bool internalExamPassed,
        ContractCompletionMode completion,
        Guid issuedBy,
        DateOnly today,
        DateTime utcNow)
    {
        if (Status == ContractStatus.Terminated)
            return Result.Failure(DomainErrors.Contract.Terminated);

        if (HasCertificate)
            return Result.Failure(DomainErrors.Contract.CertificateAlreadyIssued);

        if (!internalExamPassed)
            return Result.Failure(DomainErrors.Contract.InternalExamNotPassed);

        var byResult = Guard.NotEmpty(issuedBy, DomainErrors.Contract.UserIdEmpty);
        if (byResult.IsFailure)
            return Result.Failure(byResult.Error);

        var numberResult = ValidateCertificate(number, issuedOn, today);
        if (numberResult.IsFailure)
            return Result.Failure(numberResult.Error);

        var completes = completion == ContractCompletionMode.OnCertificate && Status == ContractStatus.Active;
        if (completes && Debt.IsPositive)
            return Result.Failure(DomainErrors.Contract.OutstandingDebt);

        CertificateNumber = numberResult.Value;
        CertificateIssuedOn = issuedOn;
        CertificateIssuedBy = issuedBy;

        if (completes)
            Close(ContractStatus.Completed, issuedOn, null, utcNow);

        return Result.Success();
    }

    /// <summary>Corrects the number or the day of an issued certificate.</summary>
    /// <param name="number">The number. Required; the caller checks it is unique in the school.</param>
    /// <param name="issuedOn">The day of issue; not before the start and not after the current day.</param>
    /// <param name="today">The current day of the school.</param>
    /// <returns>A failure if no certificate is issued or a value is not valid.</returns>
    public Result CorrectCertificate(string? number, DateOnly issuedOn, DateOnly today)
    {
        if (!HasCertificate)
            return Result.Failure(DomainErrors.Contract.NoCertificate);

        var numberResult = ValidateCertificate(number, issuedOn, today);
        if (numberResult.IsFailure)
            return Result.Failure(numberResult.Error);

        CertificateNumber = numberResult.Value;
        CertificateIssuedOn = issuedOn;

        return Result.Success();
    }

    /// <summary>
    /// Stores the stage worked out from the facts of the training and raises <see cref="StudentStageChangedDomainEvent"/>
    /// when it changes. A terminated contract stays at <see cref="StudentStage.Terminated"/>.
    /// </summary>
    /// <param name="stage">The stage worked out.</param>
    /// <param name="isAdmitted">Whether the student is admitted to the internal exam now.</param>
    /// <param name="today">The current day of the school, kept as the day of admission when first admitted.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns><see langword="true"/> if the stage or the day of admission changed.</returns>
    public bool ApplyStage(StudentStage stage, bool isAdmitted, DateOnly today, DateTime utcNow)
    {
        if (Status == ContractStatus.Terminated)
            stage = StudentStage.Terminated;
        else if (!Enum.IsDefined(stage) || stage == StudentStage.Terminated)
            throw new ArgumentOutOfRangeException(nameof(stage), stage, "Only a terminated contract is at the terminated stage.");

        var admittedOn = AdmittedOn;
        if (stage == StudentStage.Learning)
            admittedOn = null;
        else if (isAdmitted && stage != StudentStage.Terminated)
            admittedOn ??= today;

        var changed = admittedOn != AdmittedOn || stage != Stage;
        AdmittedOn = admittedOn;

        if (stage != Stage)
        {
            var previous = Stage;
            Stage = stage;
            RaiseDomainEvent(new StudentStageChangedDomainEvent(Id, StudentId, previous, stage, utcNow));
        }

        return changed;
    }

    private Result<string> ValidateCertificate(string? number, DateOnly issuedOn, DateOnly today)
    {
        var numberResult = Guard.RequiredText(
            number, MaxCertificateNumberLength, DomainErrors.Contract.CertificateNumberEmpty, DomainErrors.Contract.CertificateNumberTooLong);
        if (numberResult.IsFailure)
            return numberResult;

        if (issuedOn < StartDate || issuedOn > today)
            return Result.Failure<string>(DomainErrors.Contract.CertificateDateOutOfRange);

        return numberResult;
    }
}
