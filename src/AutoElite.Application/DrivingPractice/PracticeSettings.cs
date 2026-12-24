using AutoElite.Application.Pricing;
using AutoElite.Application.Settings;

namespace AutoElite.Application.DrivingPractice;

/// <summary>The school's rules of booking and missed lessons, as the settings page shows and edits them.</summary>
/// <param name="MaxActiveBookings">How many lessons ahead a student may have at once.</param>
/// <param name="MaxHoursPerDay">The most hours a student books for a day.</param>
/// <param name="MaxHoursPerWeek">The most hours a student books for a week.</param>
/// <param name="BookingHorizonDays">How many days ahead students book.</param>
/// <param name="OnlyPaidHours">Whether students book only the hours they paid for.</param>
/// <param name="BlockOnOverdueDebt">Whether an overdue debt stops booking.</param>
/// <param name="InstructorChoice">Whom a student may book besides the own instructor.</param>
/// <param name="StudentChangesInstructor">Whether a student may change the own instructor.</param>
/// <param name="MissedLesson">What follows a late cancellation or a no-show.</param>
/// <param name="MissedLessonServiceId">The service charged then, if the school charges one.</param>
/// <param name="WaitingList">Whether the school keeps the waiting list.</param>
/// <param name="HoldMinutes">How long an offered window is held, in minutes.</param>
/// <param name="OpenToAllHours">A window that starts sooner is shown to everybody at once.</param>
public sealed record PracticeRulesDetails(
    int MaxActiveBookings,
    int MaxHoursPerDay,
    int MaxHoursPerWeek,
    int BookingHorizonDays,
    bool OnlyPaidHours,
    bool BlockOnOverdueDebt,
    InstructorChoice InstructorChoice,
    bool StudentChangesInstructor,
    MissedLessonConsequence MissedLesson,
    Guid? MissedLessonServiceId,
    bool WaitingList,
    int HoldMinutes,
    int OpenToAllHours)
{
    /// <summary>Reads the rules of the settings.</summary>
    /// <param name="rules">The rules.</param>
    /// <returns>The details.</returns>
    public static PracticeRulesDetails From(PracticeRules rules)
    {
        ArgumentNullException.ThrowIfNull(rules);

        return new(
            rules.MaxActiveBookings, rules.MaxHoursPerDay, rules.MaxHoursPerWeek, rules.BookingHorizonDays, rules.OnlyPaidHours,
            rules.BlockOnOverdueDebt, rules.InstructorChoice, rules.StudentChangesInstructor, rules.MissedLesson,
            rules.MissedLessonServiceId, rules.WaitingList, rules.HoldMinutes, rules.OpenToAllHours);
    }

    /// <summary>Makes the rules of the details.</summary>
    /// <returns>The rules.</returns>
    public PracticeRules ToRules() =>
        new(MaxActiveBookings, MaxHoursPerDay, MaxHoursPerWeek, BookingHorizonDays, OnlyPaidHours, BlockOnOverdueDebt,
            InstructorChoice, StudentChangesInstructor, MissedLesson, MissedLessonServiceId, WaitingList, HoldMinutes, OpenToAllHours);
}

/// <summary>Gets the school's rules of booking and missed lessons; every signed-in user may read them.</summary>
public sealed record GetPracticeRulesQuery : IQuery<PracticeRulesDetails>;

/// <summary>Handles <see cref="GetPracticeRulesQuery"/>.</summary>
internal sealed class GetPracticeRulesQueryHandler(SchoolSettingsProvider settingsProvider)
    : IQueryHandler<GetPracticeRulesQuery, PracticeRulesDetails>
{
    /// <inheritdoc />
    public async Task<Result<PracticeRulesDetails>> Handle(GetPracticeRulesQuery query, CancellationToken cancellationToken) =>
        PracticeRulesDetails.From((await settingsProvider.GetAsync(cancellationToken)).PracticeRules);
}

/// <summary>Changes the school's rules of booking and missed lessons.</summary>
/// <param name="Rules">The new rules.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record UpdatePracticeRulesCommand(PracticeRulesDetails Rules) : ICommand;

/// <summary>
/// Handles <see cref="UpdatePracticeRulesCommand"/>. The service charged for a missed lesson must be in use and must not
/// be sold by the hour: such a service adds driving hours to the contract.
/// </summary>
internal sealed class UpdatePracticeRulesCommandHandler(
    SchoolSettingsProvider settingsProvider, IAdditionalServiceRepository serviceRepository)
    : ICommandHandler<UpdatePracticeRulesCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(UpdatePracticeRulesCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command.Rules);

        var settings = await settingsProvider.GetAsync(cancellationToken);
        var rules = command.Rules.ToRules();
        if (rules.MissedLessonServiceId is { } serviceId && serviceId != settings.MissedLessonServiceId)
        {
            var service = await serviceRepository.GetByIdAsync(serviceId, cancellationToken);
            if (service is null)
                return Result.Failure(ApplicationErrors.NotFound<AdditionalService>());

            if (service.IsHidden)
                return Result.Failure(ApplicationErrors.DrivingPractice.MissedLessonServiceHidden);

            if (service.Unit == ServiceUnit.Hour)
                return Result.Failure(ApplicationErrors.DrivingPractice.MissedLessonServicePerHour);
        }

        return settings.UpdatePracticeRules(rules);
    }
}

/// <summary>Works out what follows a missed lesson by the settings of the school.</summary>
internal sealed class MissedLessons(SchoolSettingsProvider settingsProvider, IAdditionalServiceRepository serviceRepository)
{
    /// <summary>Gets the terms in force.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<MissedLessonTerms> TermsAsync(CancellationToken cancellationToken)
    {
        var settings = await settingsProvider.GetAsync(cancellationToken);
        var service = settings is { MissedLessonConsequence: MissedLessonConsequence.ChargeService, MissedLessonServiceId: { } serviceId }
            ? await serviceRepository.GetByIdAsync(serviceId, cancellationToken)
            : null;

        return new MissedLessonTerms(settings.MissedLessonConsequence, settings.StudentCancellationNotice, service);
    }
}
