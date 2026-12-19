namespace AutoElite.Mobile.Pages;

/// <summary>The medical certificate of a student, which a manager records or replaces.</summary>
public partial class MedicalCertificatePage : ContentPage
{
    /// <summary>Initializes a new instance of the <see cref="MedicalCertificatePage"/> class.</summary>
    /// <param name="viewModel">The certificate.</param>
    public MedicalCertificatePage(MedicalCertificateViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
