using AutoElite.Domain.Enums;
using AutoElite.Domain.ValueObjects;

namespace AutoElite.Domain.Entities;

/// <summary>
/// The school-wide settings that tune business rules. Each value has a sensible default and can be changed
/// by an administrator, one section of the settings page at a time: the profile of the school, the contract and the
/// money, the practice, and how people sign in.
/// </summary>
/// <remarks>
/// The school has exactly one settings record; the application layer creates it with <see cref="CreateDefault"/>
/// on first start and passes its values to the aggregates that need them.
/// </remarks>
public sealed partial class SchoolSettings : AuditableEntity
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

    /// <summary>The default number of sign-ins without a code left to a user once a code becomes required.</summary>
    public const int DefaultTwoFactorGraceSignIns = 3;

    /// <summary>The most sign-ins without a code that can be left to a user once a code becomes required.</summary>
    public const int MaxTwoFactorGraceSignIns = 10;

    /// <summary>The default number of wrong passwords or codes in a row after which sign-in is closed for a while.</summary>
    public const int DefaultMaxFailedSignIns = 5;

    /// <summary>The fewest wrong passwords or codes in a row that can close sign-in.</summary>
    public const int MinMaxFailedSignIns = 3;

    /// <summary>The most wrong passwords or codes in a row that can be allowed before sign-in closes.</summary>
    public const int MaxMaxFailedSignIns = 20;

    /// <summary>The default number of years the log of access to personal data keeps an entry.</summary>
    public const int DefaultAccessLogRetentionYears = 3;

    /// <summary>The fewest years the log of access to personal data can keep an entry.</summary>
    public const int MinAccessLogRetentionYears = 1;

    /// <summary>The most years the log of access to personal data can keep an entry.</summary>
    public const int MaxAccessLogRetentionYears = 10;

    /// <summary>The default limit of leads in progress shared by every manager.</summary>
    public const int DefaultSharedLeadLimit = User.DefaultLeadLimit;

    /// <summary>The most managers that can have a limit of their own besides the shared one.</summary>
    public const int MaxLeadLimitExceptions = 500;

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

    /// <summary>The default time a device marked as the user's own is not asked for a code.</summary>
    public static readonly TimeSpan DefaultTrustedDeviceLifetime = TimeSpan.FromDays(30);

    /// <summary>The longest time a device can be spared the code; zero asks for the code at every sign-in.</summary>
    public static readonly TimeSpan MaxTrustedDeviceLifetime = TimeSpan.FromDays(90);

    /// <summary>The default time sign-in stays closed after too many wrong passwords or codes.</summary>
    public static readonly TimeSpan DefaultLockoutDuration = TimeSpan.FromMinutes(15);

    /// <summary>The shortest time sign-in can stay closed.</summary>
    public static readonly TimeSpan MinLockoutDuration = TimeSpan.FromMinutes(1);

    /// <summary>The longest time sign-in can stay closed.</summary>
    public static readonly TimeSpan MaxLockoutDuration = TimeSpan.FromHours(24);

    /// <summary>The default time a session lives without being used before the password is asked again.</summary>
    public static readonly TimeSpan DefaultSessionIdleLifetime = TimeSpan.FromDays(30);

    /// <summary>The shortest time a session can live without being used.</summary>
    public static readonly TimeSpan MinSessionIdleLifetime = TimeSpan.FromDays(1);

    /// <summary>The longest time a session can live without being used.</summary>
    public static readonly TimeSpan MaxSessionIdleLifetime = TimeSpan.FromDays(90);

    /// <summary>The longest time before a next contact with a lead its reminder can be sent.</summary>
    public static readonly TimeSpan MaxNextContactReminderLeadTime = TimeSpan.FromHours(24);

    private static readonly TimeSpan[] _defaultLessonReminderLeadTimes = [TimeSpan.FromHours(24), TimeSpan.FromHours(2)];

    // A manager sees the contracts, payments and contacts of whole branches, so the code is asked of managers too.
    private static readonly UserRole[] _defaultTwoFactorRoles = [UserRole.Manager];

    // Not read-only, so that the persistence layer can load the stored lists into them.
    private List<TimeSpan> _lessonReminderLeadTimes = [];
    private List<PaymentMethod> _acceptedPaymentMethods = [];
    private List<UserRole> _twoFactorRoles = [];
    private readonly List<LeadLimitException> _leadLimitExceptions = [];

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

    /// <summary>
    /// Gets the roles besides the administrator whose holders must sign in with a code from an authenticator app, in the
    /// order of <see cref="UserRole"/>. The administrator always must: see <see cref="RequiresTwoFactor"/>.
    /// </summary>
    public IReadOnlyList<UserRole> TwoFactorRoles => _twoFactorRoles.AsReadOnly();

    /// <summary>
    /// Gets how many sign-ins without a code are left to a user once a code becomes required for them, from 0 to
    /// <see cref="MaxTwoFactorGraceSignIns"/>; after them the user must set up the code before doing anything else.
    /// </summary>
    public int TwoFactorGraceSignIns { get; private set; }

    /// <summary>
    /// Gets how long a device the user marked as their own is not asked for the code, up to
    /// <see cref="MaxTrustedDeviceLifetime"/>; zero asks for it at every sign-in.
    /// </summary>
    public TimeSpan TrustedDeviceLifetime { get; private set; }

    /// <summary>
    /// Gets how many wrong passwords or codes in a row close sign-in to the account, from <see cref="MinMaxFailedSignIns"/>
    /// to <see cref="MaxMaxFailedSignIns"/>. Passwords and codes are counted together.
    /// </summary>
    public int MaxFailedSignIns { get; private set; }

    /// <summary>
    /// Gets how long sign-in stays closed after too many wrong passwords or codes, from <see cref="MinLockoutDuration"/>
    /// to <see cref="MaxLockoutDuration"/>.
    /// </summary>
    public TimeSpan LockoutDuration { get; private set; }

    /// <summary>
    /// Gets how long a session lives without being used before the password is asked again, from
    /// <see cref="MinSessionIdleLifetime"/> to <see cref="MaxSessionIdleLifetime"/>.
    /// </summary>
    public TimeSpan SessionIdleLifetime { get; private set; }

    /// <summary>
    /// Gets how many years the log of access to personal data keeps an entry, from <see cref="MinAccessLogRetentionYears"/>
    /// to <see cref="MaxAccessLogRetentionYears"/>; older entries are deleted.
    /// </summary>
    public int AccessLogRetentionYears { get; private set; }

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
        ApplySignIn(
            _defaultTwoFactorRoles,
            DefaultTwoFactorGraceSignIns,
            DefaultTrustedDeviceLifetime,
            DefaultMaxFailedSignIns,
            DefaultLockoutDuration,
            DefaultSessionIdleLifetime,
            DefaultAccessLogRetentionYears);
    }

    /// <summary>Gets how a new lead without a manager finds one.</summary>
    public LeadDistribution LeadDistribution { get; private set; } = LeadDistribution.FirstToTake;

    /// <summary>Gets how the number of leads in progress a manager may work on at a time is set.</summary>
    public LeadLimitMode LeadLimitMode { get; private set; } = LeadLimitMode.PerManager;

    /// <summary>
    /// Gets the limit of leads in progress shared by every manager, for <see cref="LeadLimitMode.Shared"/> and
    /// <see cref="LeadLimitMode.SharedWithExceptions"/>.
    /// </summary>
    public int SharedLeadLimit { get; private set; } = DefaultSharedLeadLimit;

    /// <summary>Gets the managers with a limit of their own, for <see cref="LeadLimitMode.SharedWithExceptions"/>.</summary>
    public IReadOnlyList<LeadLimitException> LeadLimitExceptions => _leadLimitExceptions.AsReadOnly();

    /// <summary>
    /// Gets how long before a planned contact with a lead its manager is reminded, from zero, which reminds at the time
    /// itself, to <see cref="MaxNextContactReminderLeadTime"/>.
    /// </summary>
    public TimeSpan NextContactReminderLeadTime { get; private set; }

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

    /// <summary>
    /// Determines whether a user with these roles must sign in with a code from an authenticator app: an administrator
    /// always, anyone else if one of their roles is among <see cref="TwoFactorRoles"/>.
    /// </summary>
    /// <param name="roles">The roles of the user.</param>
    public bool RequiresTwoFactor(IEnumerable<UserRole> roles)
    {
        ArgumentNullException.ThrowIfNull(roles);

        return roles.Any(role => role == UserRole.Administrator || _twoFactorRoles.Contains(role));
    }

    /// <summary>Replaces the rules of signing in. Nothing changes if any value is invalid.</summary>
    /// <param name="twoFactorRoles">
    /// The roles besides the administrator whose holders must sign in with a code; the administrator, if listed, is
    /// ignored, as the administrator always must.
    /// </param>
    /// <param name="twoFactorGraceSignIns">The sign-ins without a code left once one is required, from 0 to <see cref="MaxTwoFactorGraceSignIns"/>.</param>
    /// <param name="trustedDeviceLifetime">How long a device of the user is spared the code, from zero to <see cref="MaxTrustedDeviceLifetime"/>.</param>
    /// <param name="maxFailedSignIns">The wrong passwords or codes in a row that close sign-in, from <see cref="MinMaxFailedSignIns"/> to <see cref="MaxMaxFailedSignIns"/>.</param>
    /// <param name="lockoutDuration">How long sign-in stays closed, from <see cref="MinLockoutDuration"/> to <see cref="MaxLockoutDuration"/>.</param>
    /// <param name="sessionIdleLifetime">How long an unused session lives, from <see cref="MinSessionIdleLifetime"/> to <see cref="MaxSessionIdleLifetime"/>.</param>
    /// <param name="accessLogRetentionYears">How many years the access log keeps an entry, from <see cref="MinAccessLogRetentionYears"/> to <see cref="MaxAccessLogRetentionYears"/>.</param>
    /// <returns>The first validation failure encountered, or success.</returns>
    public Result UpdateSignIn(
        IReadOnlyCollection<UserRole> twoFactorRoles,
        int twoFactorGraceSignIns,
        TimeSpan trustedDeviceLifetime,
        int maxFailedSignIns,
        TimeSpan lockoutDuration,
        TimeSpan sessionIdleLifetime,
        int accessLogRetentionYears)
    {
        ArgumentNullException.ThrowIfNull(twoFactorRoles);

        if (twoFactorRoles.Any(role => !Enum.IsDefined(role)))
            return Result.Failure(DomainErrors.SchoolSettings.TwoFactorRoleNotDefined);

        if (twoFactorGraceSignIns is < 0 or > MaxTwoFactorGraceSignIns)
            return Result.Failure(DomainErrors.SchoolSettings.GraceSignInsOutOfRange);

        if (trustedDeviceLifetime < TimeSpan.Zero || trustedDeviceLifetime > MaxTrustedDeviceLifetime)
            return Result.Failure(DomainErrors.SchoolSettings.TrustedDeviceLifetimeOutOfRange);

        if (maxFailedSignIns is < MinMaxFailedSignIns or > MaxMaxFailedSignIns)
            return Result.Failure(DomainErrors.SchoolSettings.MaxFailedSignInsOutOfRange);

        if (lockoutDuration < MinLockoutDuration || lockoutDuration > MaxLockoutDuration)
            return Result.Failure(DomainErrors.SchoolSettings.LockoutDurationOutOfRange);

        if (sessionIdleLifetime < MinSessionIdleLifetime || sessionIdleLifetime > MaxSessionIdleLifetime)
            return Result.Failure(DomainErrors.SchoolSettings.SessionIdleLifetimeOutOfRange);

        if (accessLogRetentionYears is < MinAccessLogRetentionYears or > MaxAccessLogRetentionYears)
            return Result.Failure(DomainErrors.SchoolSettings.AccessLogRetentionOutOfRange);

        ApplySignIn(
            twoFactorRoles,
            twoFactorGraceSignIns,
            trustedDeviceLifetime,
            maxFailedSignIns,
            lockoutDuration,
            sessionIdleLifetime,
            accessLogRetentionYears);

        return Result.Success();
    }

    /// <summary>Replaces the rules of leads. Nothing changes if any value is invalid.</summary>
    /// <param name="distribution">How a new lead without a manager finds one.</param>
    /// <param name="limitMode">How the limit of leads in progress is set.</param>
    /// <param name="sharedLimit">The limit shared by every manager, from 1 to <see cref="User.MaxLeadLimit"/>.</param>
    /// <param name="exceptions">
    /// The managers with a limit of their own, each once, each limit from 1 to <see cref="User.MaxLeadLimit"/>; kept
    /// whatever the mode, so that switching modes back and forth loses nothing.
    /// </param>
    /// <param name="nextContactReminderLeadTime">
    /// How long before a planned contact its manager is reminded, from zero to <see cref="MaxNextContactReminderLeadTime"/>.
    /// </param>
    /// <returns>The first validation failure encountered, or success.</returns>
    public Result UpdateLeads(
        LeadDistribution distribution,
        LeadLimitMode limitMode,
        int sharedLimit,
        IReadOnlyCollection<LeadLimitException> exceptions,
        TimeSpan nextContactReminderLeadTime)
    {
        ArgumentNullException.ThrowIfNull(exceptions);

        if (!Enum.IsDefined(distribution))
            return Result.Failure(DomainErrors.SchoolSettings.LeadDistributionNotDefined);

        if (!Enum.IsDefined(limitMode))
            return Result.Failure(DomainErrors.SchoolSettings.LeadLimitModeNotDefined);

        if (sharedLimit is < 1 or > User.MaxLeadLimit)
            return Result.Failure(DomainErrors.User.LeadLimitOutOfRange);

        if (exceptions.Count > MaxLeadLimitExceptions)
            return Result.Failure(DomainErrors.SchoolSettings.TooManyLeadLimitExceptions);

        if (exceptions.Any(exception => exception.ManagerId == Guid.Empty))
            return Result.Failure(DomainErrors.Lead.ManagerIdEmpty);

        if (exceptions.Any(exception => exception.Limit is < 1 or > User.MaxLeadLimit))
            return Result.Failure(DomainErrors.User.LeadLimitOutOfRange);

        if (exceptions.DistinctBy(exception => exception.ManagerId).Count() != exceptions.Count)
            return Result.Failure(DomainErrors.SchoolSettings.DuplicateLeadLimitException);

        if (nextContactReminderLeadTime < TimeSpan.Zero || nextContactReminderLeadTime > MaxNextContactReminderLeadTime)
            return Result.Failure(DomainErrors.SchoolSettings.NextContactReminderOutOfRange);

        LeadDistribution = distribution;
        LeadLimitMode = limitMode;
        SharedLeadLimit = sharedLimit;
        _leadLimitExceptions.Clear();
        _leadLimitExceptions.AddRange(exceptions.Select(exception => new LeadLimitException(exception.ManagerId, exception.Limit)));
        NextContactReminderLeadTime = nextContactReminderLeadTime;

        return Result.Success();
    }

    /// <summary>Works out the leads in progress a manager may work on at a time, by the limit mode.</summary>
    /// <param name="managerId">The identifier of the manager.</param>
    /// <param name="personalLimit">The limit on the card of the manager, used by <see cref="LeadLimitMode.PerManager"/>.</param>
    /// <returns>The limit, or <see langword="null"/> if the manager has none.</returns>
    public int? LeadLimitFor(Guid managerId, int personalLimit) => LeadLimitMode switch
    {
        LeadLimitMode.None => null,
        LeadLimitMode.Shared => SharedLeadLimit,
        LeadLimitMode.SharedWithExceptions =>
            _leadLimitExceptions.FirstOrDefault(exception => exception.ManagerId == managerId)?.Limit ?? SharedLeadLimit,
        _ => personalLimit
    };

    private void ApplySignIn(
        IEnumerable<UserRole> twoFactorRoles,
        int twoFactorGraceSignIns,
        TimeSpan trustedDeviceLifetime,
        int maxFailedSignIns,
        TimeSpan lockoutDuration,
        TimeSpan sessionIdleLifetime,
        int accessLogRetentionYears)
    {
        _twoFactorRoles.Clear();
        _twoFactorRoles.AddRange(twoFactorRoles.Where(role => role != UserRole.Administrator).Distinct().Order());
        TwoFactorGraceSignIns = twoFactorGraceSignIns;
        TrustedDeviceLifetime = trustedDeviceLifetime;
        MaxFailedSignIns = maxFailedSignIns;
        LockoutDuration = lockoutDuration;
        SessionIdleLifetime = sessionIdleLifetime;
        AccessLogRetentionYears = accessLogRetentionYears;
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
