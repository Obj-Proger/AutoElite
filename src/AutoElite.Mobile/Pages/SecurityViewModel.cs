using System.Collections.ObjectModel;
using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Controls;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Session;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// The security of the account, opened from the profile: the password and the email address, a page of their own;
/// whether the user signs in with a code, turned on by its setup and off with a code where the role allows it; the
/// recovery codes, renewed with a code and shown once; and the sessions on this phone and the other devices, each of
/// the others ended alone or all at once.
/// </summary>
/// <param name="account">The account of the user.</param>
/// <param name="time">The clock.</param>
public sealed class SecurityViewModel(UserAccount account, TimeProvider time) : ViewModel
{
    // The status of the sign-in code, as last read.
    private TwoFactorStatus? _status;

    /// <summary>Gets a value indicating whether the user signs in with a code.</summary>
    public bool IsTwoFactorOn
    {
        get;
        private set
        {
            if (!SetProperty(ref field, value))
                return;

            OnPropertyChanged(nameof(TwoFactorState));
            OnPropertyChanged(nameof(TwoFactorTone));
            OnPropertyChanged(nameof(CanTurnOn));
        }
    }

    /// <summary>Gets whether the code is on or off, for its badge.</summary>
    public string TwoFactorState => IsTwoFactorOn ? AppTexts.Get("Security.TwoFactorOn") : AppTexts.Get("Security.TwoFactorOff");

    /// <summary>Gets the tone of the badge: green when the code is on.</summary>
    public StatusTone TwoFactorTone => IsTwoFactorOn ? StatusTone.Success : StatusTone.Neutral;

    /// <summary>Gets what the code does and whether the role of the user must use it.</summary>
    public string TwoFactorHint
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets a value indicating whether the code can be turned on.</summary>
    public bool CanTurnOn => !IsTwoFactorOn && IsLoaded;

    /// <summary>Gets a value indicating whether the code can be turned off: it is on and the role does not require it.</summary>
    public bool CanTurnOff
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets how many recovery codes are left.</summary>
    public string RecoveryCodesLeft
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the new recovery codes, shown once after they are renewed.</summary>
    public ObservableCollection<string> NewCodes { get; } = [];

    /// <summary>Gets a value indicating whether new recovery codes are shown.</summary>
    public bool HasNewCodes
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the sessions of the user, this phone first.</summary>
    public ObservableCollection<SessionEntry> Sessions { get; } = [];

    /// <summary>Gets a value indicating whether there are sessions on other devices to end.</summary>
    public bool HasOtherSessions
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the state of the account is read.</summary>
    public bool IsLoaded
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(CanTurnOn));
        }
    }

    /// <summary>Gets what was done or why it failed, or <see langword="null"/>.</summary>
    public string? Message
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the tone of the message.</summary>
    public StatusTone MessageTone
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the page reads or sends something.</summary>
    public bool IsBusy
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the command that opens the password and the email address.</summary>
    public Command PasswordCommand => field ??= new Command(async () => await Routes.OpenAsync(Routes.Password));

    /// <summary>Gets the command that opens the setup of the sign-in code.</summary>
    public Command TurnOnCommand => field ??= new Command(async () => await Routes.OpenAsync(Routes.TwoFactorSetup));

    /// <summary>Gets the command that turns the sign-in code off with a code.</summary>
    public Command TurnOffCommand => field ??= new Command(async () => await TurnOffAsync());

    /// <summary>Gets the command that renews the recovery codes with a code.</summary>
    public Command RenewCodesCommand => field ??= new Command(async () => await RenewCodesAsync());

    /// <summary>Gets the command that shares the new recovery codes.</summary>
    public Command ShareCodesCommand => field ??= new Command(async () => await RecoveryCodeSharing.ShareAsync(NewCodes));

    /// <summary>Gets the command that hides the new recovery codes once they are kept.</summary>
    public Command CodesKeptCommand => field ??= new Command(HideNewCodes);

    /// <summary>Gets the command that ends every session but the one of this phone.</summary>
    public Command EndOthersCommand => field ??= new Command(async () => await EndOthersAsync());

    /// <summary>Reads the state of the sign-in code and the sessions.</summary>
    /// <returns>A task that completes when the page is up to date.</returns>
    public async Task LoadAsync()
    {
        IsBusy = true;
        try
        {
            _status = await account.GetTwoFactorAsync(CancellationToken.None);
            ShowStatus(_status);
            ShowSessions(await account.ListSessionsAsync(CancellationToken.None));
            IsLoaded = true;
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException
            or InvalidOperationException)
        {
            Show(ProblemTexts.Of(exception), StatusTone.Danger);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ShowStatus(TwoFactorStatus status)
    {
        IsTwoFactorOn = status.Enabled == true;
        CanTurnOff = IsTwoFactorOn && status.Required != true;
        var requirement = status.Required == true
            ? AppTexts.Get("Security.TwoFactorRequired")
            : AppTexts.Get("Security.TwoFactorOptional");
        TwoFactorHint = $"{AppTexts.Get("Security.TwoFactorHint")} {requirement}";
        RecoveryCodesLeft = AppTexts.Format("Security.CodesLeft", status.RecoveryCodesLeft ?? 0);
    }

    private void ShowSessions(IReadOnlyList<SessionDetails> sessions)
    {
        Sessions.Clear();
        foreach (var session in sessions.OrderByDescending(session => session.IsCurrent == true)
                     .ThenByDescending(session => session.LastActiveAtUtc))
        {
            if (session.Id is not { } id)
                continue;

            var name = session.DeviceName is { Length: > 0 } device ? device : AppTexts.Get("Security.UnknownDevice");
            var details = session.IsCurrent == true
                ? string.Join(" · ", new[] { AppTexts.Get("Security.ThisDevice"), session.Address }.Where(part => part is { Length: > 0 }))
                : string.Join(" · ", new[] { session.Address, WhenOf(session.LastActiveAtUtc) }.Where(part => part is { Length: > 0 }));
            Sessions.Add(new SessionEntry(
                id, IconOf(name), name, details, session.IsCurrent == true, new Command(async () => await EndAsync(id, name))));
        }

        HasOtherSessions = Sessions.Any(session => !session.IsCurrent);
    }

    // A phone for the names the application and the mobile browsers give, a computer for the rest.
    private static string IconOf(string deviceName) =>
        deviceName.Contains("Android", StringComparison.OrdinalIgnoreCase)
        || deviceName.Contains("iPhone", StringComparison.OrdinalIgnoreCase)
        || deviceName.Contains("Pixel", StringComparison.OrdinalIgnoreCase)
        || deviceName.Contains("Galaxy", StringComparison.OrdinalIgnoreCase)
            ? "smartphone"
            : "monitor";

    // When the session was last used: the time for today, else the date and the time.
    private string? WhenOf(DateTimeOffset? moment)
    {
        if (moment is not { } value)
            return null;

        var local = TimeZoneInfo.ConvertTime(value, time.LocalTimeZone);
        var today = TimeZoneInfo.ConvertTime(time.GetUtcNow(), time.LocalTimeZone).Date;

        return local.Date == today
            ? AppTexts.Format("Security.TodayAt", local.ToString("t", CultureInfo.CurrentCulture))
            : local.ToString("g", CultureInfo.CurrentCulture);
    }

    private async Task TurnOffAsync()
    {
        if (await AskCodeAsync(AppTexts.Get("Security.TurnOffTitle"), AppTexts.Get("Security.TurnOffPrompt")) is not { } code)
            return;

        if (await SendAsync(() => account.DisableTwoFactorAsync(code, CancellationToken.None)))
        {
            HideNewCodes();
            Show(AppTexts.Get("Security.TurnedOff"), StatusTone.Success);
            await LoadAsync();
        }
    }

    private async Task RenewCodesAsync()
    {
        if (!IsTwoFactorOn)
        {
            Show(AppTexts.Get("Security.CodesNeedTwoFactor"), StatusTone.Warning);

            return;
        }

        if (await AskCodeAsync(AppTexts.Get("Security.RenewTitle"), AppTexts.Get("Security.RenewPrompt")) is not { } code)
            return;

        IReadOnlyList<string> codes = [];
        if (await SendAsync(async () => codes = await account.RenewRecoveryCodesAsync(code, CancellationToken.None)))
        {
            NewCodes.Clear();
            foreach (var newCode in codes)
                NewCodes.Add(newCode);

            HasNewCodes = NewCodes.Count > 0;
            RecoveryCodesLeft = AppTexts.Format("Security.CodesLeft", NewCodes.Count);
        }
    }

    private void HideNewCodes()
    {
        NewCodes.Clear();
        HasNewCodes = false;
    }

    private async Task EndAsync(Guid sessionId, string name)
    {
        if (!await Shell.Current.DisplayAlertAsync(
                AppTexts.Get("Security.EndTitle"), AppTexts.Format("Security.EndPrompt", name),
                AppTexts.Get("Security.End"), AppTexts.Get("Common.Cancel")))
            return;

        if (await SendAsync(() => account.EndSessionAsync(sessionId, CancellationToken.None)))
            ShowSessions(await account.ListSessionsAsync(CancellationToken.None));
    }

    private async Task EndOthersAsync()
    {
        if (!await Shell.Current.DisplayAlertAsync(
                AppTexts.Get("Security.EndOthersTitle"), AppTexts.Get("Security.EndOthersPrompt"),
                AppTexts.Get("Security.End"), AppTexts.Get("Common.Cancel")))
            return;

        if (await SendAsync(() => account.EndOtherSessionsAsync(CancellationToken.None)))
        {
            Show(AppTexts.Get("Security.OthersEnded"), StatusTone.Success);
            ShowSessions(await account.ListSessionsAsync(CancellationToken.None));
        }
    }

    // Asks for a code of the authenticator app or a recovery code; null when the user cancels.
    private static async Task<string?> AskCodeAsync(string title, string message)
    {
        var code = await Shell.Current.DisplayPromptAsync(
            title, message, AppTexts.Get("Common.Ok"), AppTexts.Get("Common.Cancel"), "000000", maxLength: 11, keyboard: Keyboard.Text);

        return string.IsNullOrWhiteSpace(code) ? null : code.Trim();
    }

    // Sends a change; a refusal of the API or no network becomes the message, and true tells that it was done.
    private async Task<bool> SendAsync(Func<Task> change)
    {
        IsBusy = true;
        Message = null;
        try
        {
            await change();

            return true;
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Show(ProblemTexts.Of(exception), StatusTone.Danger);

            return false;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void Show(string message, StatusTone tone)
    {
        MessageTone = tone;
        Message = message;
    }
}
