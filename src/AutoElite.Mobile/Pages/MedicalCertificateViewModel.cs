using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// The medical certificate of a student, which a manager records or replaces: its number, the categories it allows, the
/// day it was issued and the last day it is valid, a year later unless changed. A scan attached on the site is kept. It
/// needs the network.
/// </summary>
public sealed class MedicalCertificateViewModel : ViewModel, IQueryAttributable
{
    /// <summary>The name of the parameter with the <see cref="MedicalCertificateRequest"/>.</summary>
    public const string CertificateParameter = "medical";

    private readonly StudentPathBook _paths;
    private MedicalCertificateRequest? _request;

    /// <summary>Initializes a new instance of the <see cref="MedicalCertificateViewModel"/> class.</summary>
    /// <param name="paths">The ways of the students.</param>
    /// <param name="timeProvider">The clock.</param>
    public MedicalCertificateViewModel(StudentPathBook paths, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        _paths = paths;
        var today = timeProvider.GetLocalNow().Date;
        IssuedOn = today;
        ValidUntil = today.AddYears(1);
        SaveCommand = new Command(async () => await SaveAsync(), () => !IsBusy);
    }

    /// <summary>Gets the name of the student.</summary>
    public string Student
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets or sets the number of the certificate.</summary>
    public string Number
    {
        get;
        set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets or sets the categories it allows.</summary>
    public string Categories
    {
        get;
        set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>
    /// Gets or sets the day the certificate was issued; the last day it is valid follows a year later while it was not
    /// changed by hand.
    /// </summary>
    public DateTime IssuedOn
    {
        get;
        set
        {
            var previous = field;
            if (SetProperty(ref field, value) && ValidUntil == previous.AddYears(1))
                ValidUntil = value.AddYears(1);
        }
    }

    /// <summary>Gets or sets the last day the certificate is valid.</summary>
    public DateTime ValidUntil
    {
        get;
        set => SetProperty(ref field, value);
    }

    /// <summary>Gets why the certificate was not recorded, or <see langword="null"/>.</summary>
    public string? Message
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the certificate is being recorded.</summary>
    public bool IsBusy
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                SaveCommand.ChangeCanExecute();
        }
    }

    /// <summary>Gets the command that records the certificate and closes the page.</summary>
    public Command SaveCommand { get; }

    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (!query.TryGetValue(CertificateParameter, out var value) || value is not MedicalCertificateRequest request)
            return;

        _request = request;
        Student = request.Student;
        Number = request.Number ?? string.Empty;
        Categories = request.Categories ?? string.Empty;
        if (request.IssuedOn is { } issued)
            IssuedOn = issued.ToDateTime(TimeOnly.MinValue);
        if (request.ValidUntil is { } valid)
            ValidUntil = valid.ToDateTime(TimeOnly.MinValue);
    }

    private async Task SaveAsync()
    {
        if (_request is not { } request)
            return;

        if (string.IsNullOrWhiteSpace(Number))
        {
            Message = AppTexts.Get("Medical.MissingNumber");

            return;
        }

        if (ValidUntil.Date <= IssuedOn.Date)
        {
            Message = AppTexts.Get("Medical.EndBeforeIssue");

            return;
        }

        IsBusy = true;
        Message = null;
        try
        {
            await _paths.SetMedicalCertificateAsync(
                request.StudentId,
                Number.Trim(),
                string.IsNullOrWhiteSpace(Categories) ? null : Categories.Trim(),
                DateOnly.FromDateTime(IssuedOn),
                DateOnly.FromDateTime(ValidUntil),
                request.DocumentId,
                CancellationToken.None);
            await Shell.Current.GoToAsync("..");
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Message = ProblemTexts.Of(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
