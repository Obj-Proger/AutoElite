using AutoElite.Domain.Enums;
using AutoElite.Domain.ValueObjects;

namespace AutoElite.Domain.Entities;

/// <summary>
/// The school-wide settings that tune business rules. Each value has a sensible default and can be changed
/// by an administrator, one section of the settings page at a time: the profile of the school, the contract and the
/// money, and the practice.
/// </summary>
/// <remarks>
/// The school has exactly one settings record; the application layer creates it with <see cref="CreateDefault"/>
/// on first start and passes its values to the aggregates that need them.
/// </remarks>
public sealed class SchoolSettings : AuditableEntity
{
    /// <summary>The default number of latest practice grades the quality score averages.</summary>
    public const int DefaultQualityWindowSize = 10;

    /// <summary>The default rating at or below which a driving lesson rating is considered low.</summary>
    public const int DefaultLowRatingThreshold = 2;

    /// <summary>The time zone of a school that has not chosen one.</summary>
    public const string DefaultTimeZoneId = "Europe/Moscow";

    /// <summary>The name of a school that has not given its own.</summary>
    public const string DefaultName = "AutoElite";

    /// <summary>The longest name of the school.</summary>
    public const int MaxNameLength = 200;

    /// <summary>The longest description of the school.</summary>
    public const int MaxDescriptionLength = 4000;

    /// <summary>The most lesson reminders that can be configured.</summary>
    public const int MaxLessonReminders = 3;

    private const int MinQualityWindowSize = 1;
    private const int MinLowRatingThreshold = 1;
    private const int MaxLowRatingThreshold = 4;

    /// <summary>The default time before a lesson after which a student can no longer cancel it.</summary>
    public static readonly TimeSpan DefaultStudentCancellationNotice = TimeSpan.FromHours(24);

    /// <summary>The longest student cancellation notice that can be configured.</summary>
    public static readonly TimeSpan MaxStudentCancellationNotice = TimeSpan.FromHours(72);

    /// <summary>The shortest time before a lesson a reminder can be sent.</summary>
    public static readonly TimeSpan MinReminderLeadTime = TimeSpan.FromMinutes(15);

    /// <summary>The longest time before a lesson a reminder can be sent.</summary>
    public static readonly TimeSpan MaxReminderLeadTime = TimeSpan.FromDays(7);

    private static readonly TimeSpan[] _defaultLessonReminderLeadTimes = [TimeSpan.FromHours(24), TimeSpan.FromHours(2)];

    // Not read-only, so that the persistence layer can load the stored lists into them.
    private List<TimeSpan> _lessonReminderLeadTimes = [];
    private List<PaymentMethod> _acceptedPaymentMethods = [];

    /// <summary>Gets the name of the school, which the public website and the letters show.</summary>
    public string Name { get; private set; } = DefaultName;

    /// <summary>Gets what the public website tells about the school, plain text with paragraphs, if anything.</summary>
    public string? Description { get; private set; }

    /// <summary>Gets the main phone number of the school for the public website, if given.</summary>
    public PhoneNumber? Phone { get; private set; }

    /// <summary>Gets the main email address of the school for the public website, if given.</summary>
    public Email? Email { get; private set; }

    /// <summary>Gets the currency offered by default for new courses, contracts and payments.</summary>
    public Currency DefaultCurrency { get; private set; } = null!;

    /// <summary>
    /// Gets the IANA identifier of the school's time zone. Times of records not tied to a branch are shown in it;
    /// a branch has its own time zone.
    /// </summary>
    public string TimeZoneId { get; private set; } = null!;

    /// <summary>
    /// Gets how many of the latest practice grades the contract quality score averages, from 1 to
    /// <see cref="Contract.MaxStoredGrades"/>.
    /// </summary>
    public int QualityWindowSize { get; private set; }

    /// <summary>
    /// Gets the rating, from 1 to 4, at or below which a student's driving lesson rating notifies the responsible managers.
    /// </summary>
    public int LowRatingThreshold { get; private set; }

    /// <summary>
    /// Gets how long before a driving lesson the student may still cancel it, from zero to
    /// <see cref="MaxStudentCancellationNotice"/>; later only the instructor or a manager can cancel.
    /// </summary>
    public TimeSpan StudentCancellationNotice { get; private set; }

    /// <summary>
    /// Gets how long before a lesson the participants are reminded, longest first. Empty if reminders are turned off.
    /// </summary>
    public IReadOnlyList<TimeSpan> LessonReminderLeadTimes => _lessonReminderLeadTimes.AsReadOnly();

    /// <summary>
    /// Gets the ways the school takes money, in the order of <see cref="PaymentMethod"/>; at least one. Payments already
    /// recorded keep their method when the school stops taking it.
    /// </summary>
    public IReadOnlyList<PaymentMethod> AcceptedPaymentMethods => _acceptedPaymentMethods.AsReadOnly();

    private SchoolSettings(
        Guid id,
        Currency defaultCurrency,
        string timeZoneId,
        int qualityWindowSize,
        int lowRatingThreshold,
        TimeSpan studentCancellationNotice,
        IEnumerable<TimeSpan> lessonReminderLeadTimes) : base(id)
    {
        DefaultCurrency = defaultCurrency;
        TimeZoneId = timeZoneId;
        ApplyPractice(studentCancellationNotice, lessonReminderLeadTimes, qualityWindowSize, lowRatingThreshold);
        _acceptedPaymentMethods.AddRange(Enum.GetValues<PaymentMethod>());
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private SchoolSettings()
    {
    }

    /// <summary>Creates the settings with the default values.</summary>
    /// <param name="defaultCurrency">The school's main currency.</param>
    /// <returns>
    /// The settings with the default values, <see cref="DefaultTimeZoneId"/> and every payment method among them, and the
    /// currency.
    /// </returns>
    public static SchoolSettings CreateDefault(Currency defaultCurrency)
    {
        return new SchoolSettings(
            Guid.CreateVersion7(),
            defaultCurrency,
            DefaultTimeZoneId,
            DefaultQualityWindowSize,
            DefaultLowRatingThreshold,
            DefaultStudentCancellationNotice,
            _defaultLessonReminderLeadTimes);
    }

    /// <summary>
    /// Replaces how the school presents itself on the public website, and its time zone. Nothing changes if a value is
    /// invalid.
    /// </summary>
    /// <param name="name">The name of the school. Required.</param>
    /// <param name="description">What the website tells about the school, if anything.</param>
    /// <param name="phone">The main phone number, if given.</param>
    /// <param name="email">The main email address, if given.</param>
    /// <param name="timeZoneId">
    /// The IANA identifier of the school's time zone, for example <c>Asia/Yekaterinburg</c>; times of records not tied to
    /// a branch are shown in it.
    /// </param>
    /// <returns>The first validation failure encountered, or success.</returns>
    public Result UpdateProfile(string? name, string? description, PhoneNumber? phone, Email? email, string? timeZoneId)
    {
        var nameResult = Guard.RequiredText(name, MaxNameLength, DomainErrors.SchoolSettings.NameEmpty, DomainErrors.SchoolSettings.NameTooLong);
        if (nameResult.IsFailure)
            return Result.Failure(nameResult.Error);

        var descriptionResult = Guard.OptionalText(description, MaxDescriptionLength, DomainErrors.SchoolSettings.DescriptionTooLong);
        if (descriptionResult.IsFailure)
            return Result.Failure(descriptionResult.Error);

        var timeZoneResult = Guard.IanaTimeZone(
            timeZoneId, DomainErrors.SchoolSettings.TimeZoneEmpty, DomainErrors.SchoolSettings.TimeZoneUnknown);
        if (timeZoneResult.IsFailure)
            return Result.Failure(timeZoneResult.Error);

        Name = nameResult.Value;
        Description = descriptionResult.Value;
        Phone = phone;
        Email = email;
        TimeZoneId = timeZoneResult.Value;

        return Result.Success();
    }

    /// <summary>Replaces the money settings: the currency offered by default and the ways the school takes money.</summary>
    /// <param name="defaultCurrency">The currency offered by default; existing amounts keep their currency.</param>
    /// <param name="acceptedPaymentMethods">The ways the school takes money; at least one, each a defined method.</param>
    /// <returns>The first validation failure encountered, or success.</returns>
    public Result UpdateMoney(Currency defaultCurrency, IReadOnlyCollection<PaymentMethod> acceptedPaymentMethods)
    {
        ArgumentNullException.ThrowIfNull(defaultCurrency);
        ArgumentNullException.ThrowIfNull(acceptedPaymentMethods);

        if (acceptedPaymentMethods.Any(method => !Enum.IsDefined(method)))
            return Result.Failure(DomainErrors.SchoolSettings.PaymentMethodNotDefined);

        if (acceptedPaymentMethods.Count == 0)
            return Result.Failure(DomainErrors.SchoolSettings.NoPaymentMethods);

        DefaultCurrency = defaultCurrency;
        _acceptedPaymentMethods.Clear();
        _acceptedPaymentMethods.AddRange(acceptedPaymentMethods.Distinct().Order());

        return Result.Success();
    }

    /// <summary>Checks whether the school takes money this way, for a payment that is being recorded.</summary>
    /// <param name="method">The way the money is paid.</param>
    public bool Accepts(PaymentMethod method) => _acceptedPaymentMethods.Contains(method);

    /// <summary>Replaces the rules of the practice. Nothing changes if any value is invalid.</summary>
    /// <param name="studentCancellationNotice">The student cancellation notice, from zero to <see cref="MaxStudentCancellationNotice"/>.</param>
    /// <param name="lessonReminderLeadTimes">
    /// Up to <see cref="MaxLessonReminders"/> distinct lead times, each from <see cref="MinReminderLeadTime"/> to
    /// <see cref="MaxReminderLeadTime"/>; empty turns reminders off.
    /// </param>
    /// <param name="qualityWindowSize">The quality window, from 1 to <see cref="Contract.MaxStoredGrades"/>.</param>
    /// <param name="lowRatingThreshold">The low rating threshold, from 1 to 4.</param>
    /// <returns>The first validation failure encountered, or success.</returns>
    public Result UpdatePractice(
        TimeSpan studentCancellationNotice,
        IReadOnlyCollection<TimeSpan> lessonReminderLeadTimes,
        int qualityWindowSize,
        int lowRatingThreshold)
    {
        ArgumentNullException.ThrowIfNull(lessonReminderLeadTimes);

        if (studentCancellationNotice < TimeSpan.Zero || studentCancellationNotice > MaxStudentCancellationNotice)
            return Result.Failure(DomainErrors.SchoolSettings.CancellationNoticeOutOfRange);

        var remindersResult = ValidateReminders(lessonReminderLeadTimes);
        if (remindersResult.IsFailure)
            return remindersResult;

        if (qualityWindowSize is < MinQualityWindowSize or > Contract.MaxStoredGrades)
            return Result.Failure(DomainErrors.SchoolSettings.QualityWindowOutOfRange);

        if (lowRatingThreshold is < MinLowRatingThreshold or > MaxLowRatingThreshold)
            return Result.Failure(DomainErrors.SchoolSettings.LowRatingThresholdOutOfRange);

        ApplyPractice(studentCancellationNotice, lessonReminderLeadTimes, qualityWindowSize, lowRatingThreshold);

        return Result.Success();
    }

    private static Result ValidateReminders(IReadOnlyCollection<TimeSpan> leadTimes)
    {
        if (leadTimes.Count > MaxLessonReminders)
            return Result.Failure(DomainErrors.SchoolSettings.TooManyReminders);

        if (leadTimes.Any(leadTime => leadTime < MinReminderLeadTime || leadTime > MaxReminderLeadTime))
            return Result.Failure(DomainErrors.SchoolSettings.ReminderLeadTimeOutOfRange);

        if (leadTimes.Distinct().Count() != leadTimes.Count)
            return Result.Failure(DomainErrors.SchoolSettings.DuplicateReminder);

        return Result.Success();
    }

    private void ApplyPractice(
        TimeSpan studentCancellationNotice,
        IEnumerable<TimeSpan> lessonReminderLeadTimes,
        int qualityWindowSize,
        int lowRatingThreshold)
    {
        StudentCancellationNotice = studentCancellationNotice;
        QualityWindowSize = qualityWindowSize;
        LowRatingThreshold = lowRatingThreshold;
        _lessonReminderLeadTimes.Clear();
        _lessonReminderLeadTimes.AddRange(lessonReminderLeadTimes.OrderDescending());
    }
}
