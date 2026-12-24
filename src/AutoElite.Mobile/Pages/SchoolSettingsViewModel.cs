using AutoElite.Client.Api.Models;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// The settings of the school for its administrator, as a menu of sections: the profile of the school, the contract and
/// money, the practice, the lists of the school and what each role may do. The site and its policy are edited on the
/// website.
/// </summary>
public sealed class SchoolSettingsViewModel : ViewModel
{
    /// <summary>Initializes a new instance of the <see cref="SchoolSettingsViewModel"/> class.</summary>
    public SchoolSettingsViewModel()
    {
        ProfileCommand = new Command(async () => await Routes.OpenAsync(Routes.ProfileSettings));
        MoneyCommand = new Command(async () => await Routes.OpenAsync(Routes.MoneySettings));
        PracticeCommand = new Command(async () => await Routes.OpenAsync(Routes.PracticeSettings));
        SourcesCommand = new Command(async () => await OpenListAsync(SchoolList.LeadSources));
        ReasonsCommand = new Command(async () => await OpenListAsync(SchoolList.LostReasons));
        SkillsCommand = new Command(async () => await OpenListAsync(SchoolList.DrivingSkills));
        VehiclePapersCommand = new Command(async () => await OpenListAsync(SchoolList.VehiclePapers));
        VehicleWorksCommand = new Command(async () => await OpenListAsync(SchoolList.VehicleWorks));
        StaffPapersCommand = new Command(async () => await OpenListAsync(SchoolList.StaffPapers));
        PermissionsCommand = new Command(async () => await Routes.OpenAsync(Routes.RolePermissions));
    }

    /// <summary>Gets the command that opens the profile of the school.</summary>
    public Command ProfileCommand { get; }

    /// <summary>Gets the command that opens the contract and money.</summary>
    public Command MoneyCommand { get; }

    /// <summary>Gets the command that opens the practice.</summary>
    public Command PracticeCommand { get; }

    /// <summary>Gets the command that opens the sources of leads.</summary>
    public Command SourcesCommand { get; }

    /// <summary>Gets the command that opens the reasons a lead is lost.</summary>
    public Command ReasonsCommand { get; }

    /// <summary>Gets the command that opens the skills an instructor grades.</summary>
    public Command SkillsCommand { get; }

    /// <summary>Gets the command that opens the kinds of papers of a car.</summary>
    public Command VehiclePapersCommand { get; }

    /// <summary>Gets the command that opens the kinds of work done on a car.</summary>
    public Command VehicleWorksCommand { get; }

    /// <summary>Gets the command that opens the kinds of papers of the staff.</summary>
    public Command StaffPapersCommand { get; }

    /// <summary>Gets the command that opens what each role may do.</summary>
    public Command PermissionsCommand { get; }

    private static Task OpenListAsync(SchoolList list) =>
        Routes.OpenAsync(Routes.SchoolList, new Dictionary<string, object> { [SchoolListViewModel.ListParameter] = list });
}
