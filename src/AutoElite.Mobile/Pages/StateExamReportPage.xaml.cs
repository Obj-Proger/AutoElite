namespace AutoElite.Mobile.Pages;

/// <summary>An attempt at the exam in the traffic police, reported by the student or recorded by a manager.</summary>
public partial class StateExamReportPage : ContentPage
{
    /// <summary>Initializes a new instance of the <see cref="StateExamReportPage"/> class.</summary>
    /// <param name="viewModel">The attempt.</param>
    public StateExamReportPage(StateExamReportViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
