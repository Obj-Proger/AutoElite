using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// The choice of the own instructor of a contract among those whose vehicle fits it, each with their rating and free
/// windows, and why it changes, if the user says. The student chooses for themselves and the office for a student; the
/// lessons already booked stay.
/// </summary>
public sealed class ChooseInstructorViewModel : ViewModel, IQueryAttributable
{
    /// <summary>The navigation parameter that carries the <see cref="ContractPracticeRequest"/>.</summary>
    public const string ContractParameter = "contract";

    private readonly PracticeBook _practice;
    private Guid? _contractId;
    private Guid? _currentId;
    private InstructorEntry? _chosen;

    /// <summary>Initializes a new instance of the <see cref="ChooseInstructorViewModel"/> class.</summary>
    /// <param name="practice">The instructors of a contract, and the choice.</param>
    public ChooseInstructorViewModel(PracticeBook practice)
    {
        _practice = practice;
        SaveCommand = new Command(async () => await SaveAsync(), () => !IsBusy && _chosen is not null);
    }

    /// <summary>Gets the instructors to choose from.</summary>
    public IReadOnlyList<InstructorEntry> Instructors
    {
        get;
        private set => SetProperty(ref field, value);
    } = [];

    /// <summary>Gets that there is nobody to choose, or <see langword="null"/>.</summary>
    public string? EmptyText
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether an instructor is being changed, for which a reason can be given.</summary>
    public bool IsChange
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets or sets why the instructor changes, which is optional.</summary>
    public string Reason
    {
        get;
        set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets why the instructors could not be read or the choice was not taken, or <see langword="null"/>.</summary>
    public string? Message
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the page reads or saves.</summary>
    public bool IsBusy
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                SaveCommand.ChangeCanExecute();
        }
    }

    /// <summary>Gets the command that saves the choice.</summary>
    public Command SaveCommand { get; }

    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (query.TryGetValue(ContractParameter, out var value) && value is ContractPracticeRequest request)
            _contractId = request.ContractId;
    }

    /// <summary>Reads the instructors.</summary>
    /// <returns>A task that completes when the page shows them.</returns>
    public async Task LoadAsync()
    {
        if (_contractId is not { } contractId)
            return;

        IsBusy = true;
        Message = null;
        try
        {
            _currentId = (await _practice.ReadAsync(contractId, CancellationToken.None)).Value.OwnInstructor?.Id;
            IsChange = _currentId is not null;
            var options = await _practice.ReadInstructorOptionsAsync(contractId, CancellationToken.None);
            Instructors = [.. options.Where(option => option.Id is not null).Select(EntryOf)];
            EmptyText = Instructors.Count == 0 ? AppTexts.Get("OwnInstructor.None") : null;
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

    private static string LineOf(InstructorOption option)
    {
        var nearest = option.NextFreeStartUtc is { } next
            ? AppTexts.Format("OwnInstructor.Nearest", next.ToLocalTime().ToString("d MMM", CultureInfo.CurrentCulture))
            : null;

        return LessonTexts.DetailsOf(
            option.Vehicle,
            option is { AverageRating: { } rating, RatingCount: > 0 }
                ? AppTexts.Format("OwnInstructor.Rating", rating.ToString("0.0", CultureInfo.CurrentCulture))
                : null,
            option.FreeWindows is > 0 and var windows ? AppCounts.FreeWindows(windows) : AppTexts.Get("OwnInstructor.NoWindows"),
            nearest);
    }

    private InstructorEntry EntryOf(InstructorOption option)
    {
        var isCurrent = option.Id == _currentId;
        InstructorEntry? entry = null;
        entry = new InstructorEntry
        {
            Id = option.Id!.Value,
            Name = option.Name ?? string.Empty,
            PhotoId = option.PhotoDocumentId,
            Details = isCurrent ? LessonTexts.DetailsOf(AppTexts.Get("OwnInstructor.Now"), LineOf(option)) : LineOf(option),
            ChooseCommand = new Command(() => Choose(entry!), () => !isCurrent)
        };

        return entry;
    }

    private void Choose(InstructorEntry chosen)
    {
        _chosen = chosen;
        foreach (var instructor in Instructors)
            instructor.IsChosen = instructor == chosen;

        SaveCommand.ChangeCanExecute();
    }

    private async Task SaveAsync()
    {
        if (_contractId is not { } contractId || _chosen is not { } chosen)
            return;

        IsBusy = true;
        Message = null;
        try
        {
            await _practice.ChooseInstructorAsync(
                contractId, chosen.Id, string.IsNullOrWhiteSpace(Reason) ? null : Reason.Trim(), CancellationToken.None);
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

/// <summary>An instructor to choose as the own one of a contract.</summary>
public sealed class InstructorEntry : ViewModel
{
    /// <summary>Gets the instructor.</summary>
    public required Guid Id { get; init; }

    /// <summary>Gets the full name.</summary>
    public required string Name { get; init; }

    /// <summary>Gets the profile photo, if any.</summary>
    public Guid? PhotoId { get; init; }

    /// <summary>Gets the vehicle, the rating and the free windows.</summary>
    public required string Details { get; init; }

    /// <summary>Gets the command that chooses the instructor.</summary>
    public required Command ChooseCommand { get; init; }

    /// <summary>Gets or sets a value indicating whether the instructor is chosen.</summary>
    public bool IsChosen
    {
        get;
        set => SetProperty(ref field, value);
    }
}
