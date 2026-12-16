namespace AutoElite.Mobile.Pages;

/// <summary>The settings of the school as a menu of sections, opened from the profile of an administrator.</summary>
public partial class SchoolSettingsPage : ContentPage
{
    /// <summary>Initializes a new instance of the <see cref="SchoolSettingsPage"/> class.</summary>
    /// <param name="viewModel">The state of the page.</param>
    public SchoolSettingsPage(SchoolSettingsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
