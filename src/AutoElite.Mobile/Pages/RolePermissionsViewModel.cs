using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// What each role may do beyond its main work, a section of the settings of the school: the actions grouped by the area
/// of work, each with a switch for every role it applies to. The administrator may do everything and is not listed.
/// </summary>
public sealed class RolePermissionsViewModel : SettingsSectionViewModel
{
    private readonly SchoolAdministration _school;

    /// <summary>Initializes a new instance of the <see cref="RolePermissionsViewModel"/> class.</summary>
    /// <param name="school">The settings of the school.</param>
    public RolePermissionsViewModel(SchoolAdministration school)
    {
        _school = school;
        StandardCommand = new Command(PutStandard);
    }

    /// <summary>Gets the areas of work with their actions.</summary>
    public IReadOnlyList<PermissionGroup> Groups
    {
        get;
        private set => SetProperty(ref field, value);
    } = [];

    /// <summary>Gets the command that puts every action back as it is until the school changes it.</summary>
    public Command StandardCommand { get; }

    private IEnumerable<RoleChoice> Choices => Groups.SelectMany(group => group.Actions).SelectMany(action => action.Roles);

    /// <inheritdoc />
    protected override async Task<DateTimeOffset?> ReadAsync(CancellationToken cancellationToken)
    {
        var matrix = await _school.ReadPermissionsAsync(cancellationToken);
        Groups =
        [
            .. (matrix.Value.Permissions ?? [])
                .Where(setting => setting.Permission is not null && setting.Area is not null)
                .GroupBy(setting => setting.Area!.Value)
                .Select(area => new PermissionGroup(
                    AppTexts.Get($"PermissionArea.{area.Key}"),
                    [.. area.Select(ActionOf)]))
        ];

        return matrix.IsFromCache ? matrix.SavedAt : null;
    }

    /// <inheritdoc />
    protected override int CountChanges() => Choices.Count(choice => choice.IsGranted.IsChanged);

    /// <inheritdoc />
    protected override void CancelChanges()
    {
        foreach (var choice in Choices)
            choice.IsGranted.Cancel();
    }

    /// <inheritdoc />
    protected override Task SaveChangesAsync(CancellationToken cancellationToken) =>
        _school.SavePermissionsAsync(
            Choices.Where(choice => choice.IsGranted.IsChanged).Select(choice => new RolePermissionChange
            {
                Permission = choice.Permission,
                Role = choice.Role,
                IsGranted = choice.IsGranted.Value
            }),
            cancellationToken);

    private PermissionAction ActionOf(PermissionSetting setting)
    {
        var permission = setting.Permission!.Value;

        return new PermissionAction(
            AppTexts.Get($"Permission.{permission}"),
            AppTexts.Get($"Permission.{permission}.Hint"),
            [
                .. (setting.Roles ?? []).Where(value => value.Role is not null).Select(value => new RoleChoice(
                    permission,
                    value.Role!.Value,
                    RoleTexts.Of(value.Role.Value),
                    value.GrantedByDefault == true,
                    new SettingValue<bool>(
                        value.IsGranted == true, isGranted => AppTexts.Get(isGranted ? "Settings.Yes" : "Settings.No"), Recount)))
            ]);
    }

    private void PutStandard()
    {
        foreach (var choice in Choices)
            choice.IsGranted.Value = choice.GrantedByDefault;
    }
}

/// <summary>An area of work with the actions in it.</summary>
/// <param name="Name">The name of the area, such as Payments.</param>
/// <param name="Actions">The actions of the area.</param>
public sealed record PermissionGroup(string Name, IReadOnlyList<PermissionAction> Actions);

/// <summary>An action the school allows or forbids, with a switch for every role it applies to.</summary>
/// <param name="Name">The name of the action.</param>
/// <param name="Hint">What the action covers.</param>
/// <param name="Roles">The roles it applies to.</param>
public sealed record PermissionAction(string Name, string Hint, IReadOnlyList<RoleChoice> Roles);

/// <summary>Whether a role may take an action.</summary>
/// <param name="Permission">The action.</param>
/// <param name="Role">The role.</param>
/// <param name="Name">The name of the role.</param>
/// <param name="GrantedByDefault">Whether the role may take it until the school changes that.</param>
/// <param name="IsGranted">Whether the role may take it.</param>
public sealed record RoleChoice(Permission Permission, UserRole Role, string Name, bool GrantedByDefault, SettingValue<bool> IsGranted);
