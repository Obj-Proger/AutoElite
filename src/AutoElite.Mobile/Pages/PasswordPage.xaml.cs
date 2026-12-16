namespace AutoElite.Mobile.Pages;

/// <summary>The change of the password and of the email address, opened over the profile.</summary>
public partial class PasswordPage : ContentPage
{
    /// <summary>Initializes a new instance of the <see cref="PasswordPage"/> class.</summary>
    /// <param name="viewModel">The state of the page.</param>
    public PasswordPage(PasswordViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
