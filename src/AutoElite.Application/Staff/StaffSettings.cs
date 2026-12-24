using AutoElite.Application.DrivingSlots;
using AutoElite.Application.Settings;
using AutoElite.Application.Users;

namespace AutoElite.Application.Staff;

/// <summary>The school's rules for its staff, as the settings page shows and edits them.</summary>
/// <param name="PaperReminderDays">How many days before a document ends a reminder is sent.</param>
/// <param name="RolesWithPapers">The roles whose documents the school keeps.</param>
/// <param name="ExpiredLicenceClosesWindows">Whether no windows are open for an instructor whose licence has ended.</param>
/// <param name="VacationNeedsApproval">Whether an administrator approves vacations.</param>
/// <param name="CountsPay">Whether the pay is worked out, or only the hours.</param>
/// <param name="StaffSeeHours">Whether a member of the staff sees their own hours.</param>
/// <param name="StaffSeePay">Whether a member of the staff sees their own pay.</param>
public sealed record StaffRulesDetails(
    IReadOnlyList<int> PaperReminderDays,
    IReadOnlyList<UserRole> RolesWithPapers,
    bool ExpiredLicenceClosesWindows,
    bool VacationNeedsApproval,
    bool CountsPay,
    bool StaffSeeHours,
    bool StaffSeePay)
{
    /// <summary>Reads the rules of the settings.</summary>
    /// <param name="rules">The rules.</param>
    /// <returns>The details.</returns>
    public static StaffRulesDetails From(StaffRules rules)
    {
        ArgumentNullException.ThrowIfNull(rules);

        return new(
            rules.PaperReminderDays, rules.RolesWithPapers, rules.ExpiredLicenceClosesWindows, rules.VacationNeedsApproval,
            rules.CountsPay, rules.StaffSeeHours, rules.StaffSeePay);
    }

    /// <summary>Makes the rules of the details.</summary>
    /// <returns>The rules.</returns>
    public StaffRules ToRules() =>
        new(PaperReminderDays ?? [], RolesWithPapers ?? [], ExpiredLicenceClosesWindows, VacationNeedsApproval, CountsPay,
            StaffSeeHours, StaffSeePay);
}

/// <summary>Gets the school's rules for its staff.</summary>
[RequireRoles(UserRole.Administrator, UserRole.Manager, UserRole.TheoryInstructor, UserRole.DrivingInstructor)]
public sealed record GetStaffRulesQuery : IQuery<StaffRulesDetails>;

/// <summary>Handles <see cref="GetStaffRulesQuery"/>.</summary>
internal sealed class GetStaffRulesQueryHandler(SchoolSettingsProvider settingsProvider)
    : IQueryHandler<GetStaffRulesQuery, StaffRulesDetails>
{
    /// <inheritdoc />
    public async Task<Result<StaffRulesDetails>> Handle(GetStaffRulesQuery query, CancellationToken cancellationToken) =>
        StaffRulesDetails.From((await settingsProvider.GetAsync(cancellationToken)).StaffRules);
}

/// <summary>Changes the school's rules for its staff.</summary>
/// <param name="Rules">The new rules.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record UpdateStaffRulesCommand(StaffRulesDetails Rules) : ICommand;

/// <summary>
/// Handles <see cref="UpdateStaffRulesCommand"/>. When the rule about expired licences changes, the windows of every
/// instructor follow it at once.
/// </summary>
internal sealed class UpdateStaffRulesCommandHandler(
    SchoolSettingsProvider settingsProvider,
    IUserRoleRepository roleRepository,
    InstructorAvailability availability,
    WindowSync windowSync) : ICommandHandler<UpdateStaffRulesCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(UpdateStaffRulesCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command.Rules);

        var settings = await settingsProvider.GetAsync(cancellationToken);
        var closedBefore = settings.ExpiredLicenceClosesWindows;
        var result = settings.UpdateStaffRules(command.Rules.ToRules());
        if (result.IsFailure || closedBefore == settings.ExpiredLicenceClosesWindows)
            return result;

        foreach (var instructor in await roleRepository.GetActiveHoldersAsync(UserRole.DrivingInstructor, null, cancellationToken))
            await windowSync.ApplyAsync(await availability.GetCalendarAsync(instructor.Id, cancellationToken), cancellationToken);

        return result;
    }
}
