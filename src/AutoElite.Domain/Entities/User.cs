using AutoElite.Domain.Enums;
using AutoElite.Domain.Events;
using AutoElite.Domain.ValueObjects;

namespace AutoElite.Domain.Entities;

/// <summary>
/// Represents a user account's business profile: identity, contact details,
/// branch affiliation, and activation status.
/// </summary>
/// <remarks>
/// Authentication data (password hash, email confirmation, security stamp, refresh tokens)
/// is intentionally not part of this entity. It lives in the infrastructure layer and is
/// linked to this entity by the shared <see cref="BaseEntity.Id"/>. Roles are assigned separately.
/// </remarks>
public sealed class User : AuditableEntity
{
    /// <summary>The number of leads a manager may have in progress at a time until an administrator sets another.</summary>
    public const int DefaultLeadLimit = 10;

    /// <summary>The largest number of leads in progress that a manager may be allowed.</summary>
    public const int MaxLeadLimit = 1000;

    /// <summary>The age from which a person signs a contract alone.</summary>
    public const int AgeOfMajority = 18;

    /// <summary>The greatest age a date of birth may give.</summary>
    public const int MaxAge = 120;

    // Not read-only, so that the persistence layer can load the stored list into it.
    private List<Guid> _zoneBranchIds = [];

    /// <summary>Gets the user's full name.</summary>
    public FullName FullName { get; private set; } = null!;

    /// <summary>Gets the user's email address, which also serves as the login identifier.</summary>
    public Email Email { get; private set; } = null!;

    /// <summary>Gets the user's phone number, or <see langword="null"/> if not provided.</summary>
    public PhoneNumber? Phone { get; private set; }

    /// <summary>
    /// Gets the identifier of the document that is the user's profile photo, or <see langword="null"/> if not set.
    /// Checking that the document is the user's image is up to the caller.
    /// </summary>
    public Guid? PhotoDocumentId { get; private set; }

    /// <summary>
    /// Gets the identifier of the branch the user is assigned to,
    /// or <see langword="null"/> if the user is not tied to a specific branch.
    /// </summary>
    public Guid? BranchId { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the user works in every branch, whatever <see cref="BranchId"/> is. A manager
    /// sees the data of the branches of their work zone.
    /// </summary>
    public bool WorksInAllBranches { get; private set; }

    /// <summary>
    /// Gets the other branches of the user's work zone besides <see cref="BranchId"/>; empty when the user works in one
    /// branch or in all of them.
    /// </summary>
    public IReadOnlyList<Guid> ZoneBranchIds => _zoneBranchIds.AsReadOnly();

    /// <summary>
    /// Gets a value indicating whether the account is active.
    /// Deactivated users are kept for history but cannot be modified.
    /// </summary>
    public bool IsActive { get; private set; }

    /// <summary>Gets the language notifications and emails are written in.</summary>
    public Language PreferredLanguage { get; private set; }

    /// <summary>
    /// Gets how many leads the user, as a manager, may have in progress at a time; an administrator sets it for each
    /// manager and may still give a manager more. Taking on more is up to the caller to check.
    /// </summary>
    public int LeadLimit { get; private set; } = DefaultLeadLimit;

    /// <summary>
    /// Gets the consent the user gave to the processing of their data when they set up the account from the
    /// invitation, or <see langword="null"/> for an account set up before the school asked for one.
    /// </summary>
    public PersonalDataConsent? Consent { get; private set; }

    /// <summary>
    /// Gets the user's date of birth, or <see langword="null"/> if it is not known. A contract needs it for its
    /// student, to tell whether a legal representative must sign.
    /// </summary>
    public DateOnly? BirthDate { get; private set; }

    /// <summary>
    /// Gets the student's medical certificate, or <see langword="null"/> if none has been recorded. The school may
    /// require a valid one for admission to the internal exam.
    /// </summary>
    public MedicalCertificate? MedicalCertificate { get; private set; }

    /// <summary>
    /// Gets the day the student and the curator were last reminded that the medical certificate ends, or
    /// <see langword="null"/> if not since the certificate was recorded; a new certificate clears it.
    /// </summary>
    public DateOnly? MedicalCertificateRemindedOn { get; private set; }

    private User(Guid id, FullName fullName, Email email, PhoneNumber? phone, Guid? branchId, Language preferredLanguage) : base(id)
    {
        FullName = fullName;
        Email = email;
        Phone = phone;
        BranchId = branchId;
        PreferredLanguage = preferredLanguage;
        IsActive = true;
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private User()
    {
    }

    /// <summary>Creates a new active user and raises <see cref="UserRegisteredDomainEvent"/>.</summary>
    /// <param name="fullName">The user's validated full name.</param>
    /// <param name="email">The user's validated email address.</param>
    /// <param name="phone">The user's validated phone number, if any.</param>
    /// <param name="branchId">The branch to assign the user to, or <see langword="null"/> for none.</param>
    /// <param name="utcNow">The current UTC time, used as the event timestamp.</param>
    /// <param name="preferredLanguage">The language for notifications and emails; English unless given.</param>
    /// <returns>The created user, or a failure if <paramref name="branchId"/> is an empty GUID or the language is not defined.</returns>
    public static Result<User> Create(
        FullName fullName, Email email, PhoneNumber? phone, Guid? branchId, DateTime utcNow, Language preferredLanguage = Language.English)
    {
        var branchIdResult = ValidateBranchId(branchId);
        if (branchIdResult.IsFailure)
            return Result.Failure<User>(branchIdResult.Error);

        var languageResult = Guard.DefinedEnum(preferredLanguage, DomainErrors.User.LanguageNotDefined);
        if (languageResult.IsFailure)
            return Result.Failure<User>(languageResult.Error);

        var user = new User(Guid.CreateVersion7(), fullName, email, phone, branchId, preferredLanguage);

        user.RaiseDomainEvent(new UserRegisteredDomainEvent(user.Id, user.Email.Value, utcNow));

        return user;
    }

    /// <summary>Records the consent the user gave to the processing of their data.</summary>
    /// <param name="consent">The consent, to the version of the privacy policy the user was shown.</param>
    public void RecordConsent(PersonalDataConsent consent)
    {
        ArgumentNullException.ThrowIfNull(consent);
        Consent = consent;
    }

    /// <summary>Sets or clears the user's date of birth.</summary>
    /// <param name="birthDate">The date of birth, or <see langword="null"/> to clear it.</param>
    /// <param name="today">The current date, in the school's time zone.</param>
    /// <returns>A failure if the user is inactive, or the date is in the future or more than <see cref="MaxAge"/> years ago.</returns>
    public Result SetBirthDate(DateOnly? birthDate, DateOnly today)
    {
        if (!IsActive)
            return Result.Failure(DomainErrors.User.CannotModifyInactive);

        if (birthDate is { } date && (date > today || date < today.AddYears(-MaxAge)))
            return Result.Failure(DomainErrors.User.BirthDateOutOfRange);

        BirthDate = birthDate;

        return Result.Success();
    }

    /// <summary>Records, replaces or clears the student's medical certificate.</summary>
    /// <param name="certificate">The certificate, or <see langword="null"/> to clear it.</param>
    /// <returns>A failure if the user is inactive.</returns>
    public Result SetMedicalCertificate(MedicalCertificate? certificate)
    {
        if (!IsActive)
            return Result.Failure(DomainErrors.User.CannotModifyInactive);

        if (!Equals(MedicalCertificate, certificate))
            MedicalCertificateRemindedOn = null;

        MedicalCertificate = certificate;

        return Result.Success();
    }

    /// <summary>Records that the student and the curator were reminded that the medical certificate ends.</summary>
    /// <param name="day">The day of the reminder.</param>
    /// <returns>A failure if no certificate is recorded.</returns>
    public Result RecordMedicalCertificateReminder(DateOnly day)
    {
        if (MedicalCertificate is null)
            return Result.Failure(DomainErrors.User.NoMedicalCertificate);

        MedicalCertificateRemindedOn = day;

        return Result.Success();
    }

    /// <summary>Tells whether the user is under <see cref="AgeOfMajority"/> on a day.</summary>
    /// <param name="day">The day to check.</param>
    /// <returns><see langword="true"/> if the date of birth is known and the user is a minor on that day.</returns>
    public bool IsMinorOn(DateOnly day) => BirthDate is { } date && date.AddYears(AgeOfMajority) > day;

    /// <summary>
    /// Updates the user's full name and phone number.
    /// Passing <see langword="null"/> for <paramref name="phone"/> removes the phone number.
    /// </summary>
    /// <returns>A failure if the user is inactive.</returns>
    public Result UpdateProfile(FullName fullName, PhoneNumber? phone)
    {
        if (!IsActive)
            return Result.Failure(DomainErrors.User.CannotModifyInactive);

        FullName = fullName;
        Phone = phone;

        return Result.Success();
    }

    /// <summary>
    /// Updates the user's email address and raises <see cref="UserEmailChangedDomainEvent"/>.
    /// Uniqueness of the address among users is checked by the caller.
    /// </summary>
    /// <param name="email">The new validated email address.</param>
    /// <param name="utcNow">The current UTC time, used as the event timestamp.</param>
    /// <returns>A failure if the user is inactive or the address is unchanged.</returns>
    public Result ChangeEmail(Email email, DateTime utcNow)
    {
        if (!IsActive)
            return Result.Failure(DomainErrors.User.CannotModifyInactive);

        if (email == Email)
            return Result.Failure(DomainErrors.User.EmailUnchanged);

        var previousEmail = Email;
        Email = email;

        RaiseDomainEvent(new UserEmailChangedDomainEvent(Id, previousEmail.Value, email.Value, utcNow));

        return Result.Success();
    }

    /// <summary>Makes a document the user's profile photo. Use <see cref="RemovePhoto"/> to clear it.</summary>
    /// <param name="documentId">The document with the photo.</param>
    /// <returns>A failure if the user is inactive or the identifier is empty.</returns>
    public Result SetPhoto(Guid documentId)
    {
        if (!IsActive)
            return Result.Failure(DomainErrors.User.CannotModifyInactive);

        var documentResult = Guard.NotEmpty(documentId, DomainErrors.User.PhotoDocumentIdEmpty);
        if (documentResult.IsFailure)
            return Result.Failure(documentResult.Error);

        PhotoDocumentId = documentId;

        return Result.Success();
    }

    /// <summary>Removes the user's profile photo.</summary>
    /// <returns>A failure if the user is inactive or has no photo.</returns>
    public Result RemovePhoto()
    {
        if (!IsActive)
            return Result.Failure(DomainErrors.User.CannotModifyInactive);

        if (PhotoDocumentId is null)
            return Result.Failure(DomainErrors.User.PhotoNotSet);

        PhotoDocumentId = null;

        return Result.Success();
    }

    /// <summary>
    /// Assigns the user to a branch.
    /// Passing <see langword="null"/> removes the current branch assignment.
    /// </summary>
    /// <returns>A failure if the user is inactive, or <paramref name="branchId"/> is an empty GUID.</returns>
    public Result AssignBranch(Guid? branchId)
    {
        if (!IsActive)
            return Result.Failure(DomainErrors.User.CannotModifyInactive);

        var branchIdResult = ValidateBranchId(branchId);
        if (branchIdResult.IsFailure)
            return Result.Failure(branchIdResult.Error);

        BranchId = branchId;
        _zoneBranchIds.RemoveAll(zoneBranchId => zoneBranchId == branchId);

        return Result.Success();
    }

    /// <summary>
    /// Sets the work zone of the user: their own branch and either every branch or the other branches of the zone.
    /// Nothing changes if a value is invalid.
    /// </summary>
    /// <param name="branchId">
    /// The user's own branch, which their new records are tied to; required unless the user works in every branch.
    /// </param>
    /// <param name="worksInAllBranches">Whether the user works in every branch.</param>
    /// <param name="otherBranchIds">
    /// The other branches of the zone when the user does not work in all of them; the own branch and repeats among them
    /// are ignored.
    /// </param>
    /// <returns>A failure if the user is inactive, a branch identifier is empty, or a limited zone has no own branch.</returns>
    public Result SetWorkZone(Guid? branchId, bool worksInAllBranches, IReadOnlyCollection<Guid> otherBranchIds)
    {
        ArgumentNullException.ThrowIfNull(otherBranchIds);

        if (!IsActive)
            return Result.Failure(DomainErrors.User.CannotModifyInactive);

        var branchIdResult = ValidateBranchId(branchId);
        if (branchIdResult.IsFailure)
            return Result.Failure(branchIdResult.Error);

        if (otherBranchIds.Any(otherBranchId => otherBranchId == Guid.Empty))
            return Result.Failure(DomainErrors.User.BranchIdEmpty);

        if (!worksInAllBranches && branchId is null)
            return Result.Failure(DomainErrors.User.ZoneBranchRequired);

        BranchId = branchId;
        WorksInAllBranches = worksInAllBranches;
        _zoneBranchIds = worksInAllBranches ? [] : [.. otherBranchIds.Where(otherBranchId => otherBranchId != branchId).Distinct()];

        return Result.Success();
    }

    /// <summary>Changes the language notifications and emails are written in.</summary>
    /// <returns>A failure if the user is inactive or the language is not defined.</returns>
    public Result ChangeLanguage(Language language)
    {
        if (!IsActive)
            return Result.Failure(DomainErrors.User.CannotModifyInactive);

        var languageResult = Guard.DefinedEnum(language, DomainErrors.User.LanguageNotDefined);
        if (languageResult.IsFailure)
            return Result.Failure(languageResult.Error);

        PreferredLanguage = language;

        return Result.Success();
    }

    /// <summary>Sets how many leads the user, as a manager, may have in progress at a time.</summary>
    /// <param name="limit">The number, from 1 to <see cref="MaxLeadLimit"/>.</param>
    /// <returns>A failure if the user is inactive or the number is out of range.</returns>
    public Result SetLeadLimit(int limit)
    {
        if (!IsActive)
            return Result.Failure(DomainErrors.User.CannotModifyInactive);

        if (limit is < 1 or > MaxLeadLimit)
            return Result.Failure(DomainErrors.User.LeadLimitOutOfRange);

        LeadLimit = limit;

        return Result.Success();
    }

    /// <summary>
    /// Deactivates the user without deleting any data and raises <see cref="UserDeactivatedDomainEvent"/>.
    /// </summary>
    /// <param name="utcNow">The current UTC time, used as the event timestamp.</param>
    /// <returns>A failure if the user is already inactive.</returns>
    public Result Deactivate(DateTime utcNow)
    {
        if (!IsActive)
            return Result.Failure(DomainErrors.User.AlreadyInactive);

        IsActive = false;

        RaiseDomainEvent(new UserDeactivatedDomainEvent(Id, utcNow));

        return Result.Success();
    }

    /// <summary>Reactivates a previously deactivated user.</summary>
    /// <returns>A failure if the user is already active.</returns>
    public Result Reactivate()
    {
        if (IsActive)
            return Result.Failure(DomainErrors.User.AlreadyActive);

        IsActive = true;

        return Result.Success();
    }

    /// <summary>
    /// Validates an optional branch identifier.
    /// A <see langword="null"/> value is valid (the user is not tied to a specific branch);
    /// a non-null value must not be an empty GUID.
    /// </summary>
    private static Result ValidateBranchId(Guid? branchId)
    {
        if (branchId is null)
            return Result.Success();

        return Guard.NotEmpty(branchId.Value, DomainErrors.User.BranchIdEmpty);
    }
}
