namespace AutoElite.Mobile.Pages;

/// <summary>How an online payment of the student went, opened over the contracts once the payment service opens.</summary>
public partial class PaymentResultPage : ContentPage
{
    private readonly PaymentResultViewModel _viewModel;

    /// <summary>Initializes a new instance of the <see cref="PaymentResultPage"/> class.</summary>
    /// <param name="viewModel">The state of the page.</param>
    public PaymentResultPage(PaymentResultViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    /// <inheritdoc />
    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.Watch();
    }

    /// <inheritdoc />
    protected override void OnDisappearing()
    {
        _viewModel.StopWatching();
        base.OnDisappearing();
    }
}
