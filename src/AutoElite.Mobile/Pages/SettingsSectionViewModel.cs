using AutoElite.Mobile.Localization;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// A section of the settings of the school, edited on its page: its rules are read from the API or the device, a changed
/// rule is marked, and the bar at the bottom counts the changes, cancels them or saves them. Saving needs a network.
/// </summary>
public abstract class SettingsSectionViewModel : ViewModel
{
    /// <summary>Initializes a new instance of the <see cref="SettingsSectionViewModel"/> class.</summary>
    protected SettingsSectionViewModel()
    {
        SaveCommand = new Command(async () => await SaveAsync(), () => !IsBusy && Changes > 0);
        CancelCommand = new Command(() =>
        {
            Message = null;
            CancelChanges();
        });
    }

    /// <summary>Gets how many rules are changed and not yet saved.</summary>
    public int Changes
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                SaveCommand.ChangeCanExecute();
        }
    }

    /// <summary>Gets how saving went, or why the rules could not be read, or <see langword="null"/>.</summary>
    public string? Message
    {
        get;
        protected set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the message is a failure.</summary>
    public bool HasFailed
    {
        get;
        protected set => SetProperty(ref field, value);
    }

    /// <summary>Gets when the rules shown were read, when they come from the device without a network.</summary>
    public string? Offline
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the rules have been read and can be edited.</summary>
    public bool IsLoaded
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the changes are being saved.</summary>
    public bool IsBusy
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                SaveCommand.ChangeCanExecute();
        }
    }

    /// <summary>Gets the command that saves the changes.</summary>
    public Command SaveCommand { get; }

    /// <summary>Gets the command that puts the rules back as they were saved.</summary>
    public Command CancelCommand { get; }

    /// <summary>Reads the rules, unless some are changed and not yet saved.</summary>
    /// <returns>A task that completes when the page shows them.</returns>
    public async Task LoadAsync()
    {
        if (Changes > 0)
            return;

        try
        {
            var savedAt = await ReadAsync(CancellationToken.None);
            Offline = savedAt is { } at ? AppTexts.Format("Settings.Offline", at.ToLocalTime().ToString("g", System.Globalization.CultureInfo.CurrentCulture)) : null;
            IsLoaded = true;
            Recount();
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException
            or InvalidOperationException)
        {
            HasFailed = true;
            Message = ProblemTexts.Of(exception);
        }
    }

    /// <summary>Counts the changes again; the rules call it whenever their value changes.</summary>
    protected void Recount() => Changes = IsLoaded ? CountChanges() : 0;

    /// <summary>Reads the rules and shows them as saved.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>When the rules were read, if they come from the device; <see langword="null"/> when from the API.</returns>
    protected abstract Task<DateTimeOffset?> ReadAsync(CancellationToken cancellationToken);

    /// <summary>Counts the rules that are changed.</summary>
    /// <returns>The number of changed rules.</returns>
    protected abstract int CountChanges();

    /// <summary>Puts every rule back as it was saved.</summary>
    protected abstract void CancelChanges();

    /// <summary>Tells why the changes cannot be saved as they are, if they cannot.</summary>
    /// <returns>The reason, or <see langword="null"/>.</returns>
    protected virtual string? Validate() => null;

    /// <summary>Sends the changes to the API.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when they are saved.</returns>
    protected abstract Task SaveChangesAsync(CancellationToken cancellationToken);

    private async Task SaveAsync()
    {
        if (Validate() is { } problem)
        {
            HasFailed = true;
            Message = problem;

            return;
        }

        IsBusy = true;
        Message = null;
        try
        {
            await SaveChangesAsync(CancellationToken.None);
            await ReadAsync(CancellationToken.None);
            Recount();
            HasFailed = false;
            Message = AppTexts.Get("Settings.Saved");
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException
            or InvalidOperationException)
        {
            HasFailed = true;
            Message = ProblemTexts.Of(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
