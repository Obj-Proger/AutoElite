using System.Collections.ObjectModel;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Session;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// Setting up the sign-in code on this phone: a QR code cannot be scanned by the phone that shows it, so the
/// authenticator app is opened with the key by its otpauth link, or the key is typed into it by hand; the first code of
/// the app turns the code on, and the recovery codes are shown once, to be kept. A user whose role the school requires
/// it of comes here right after signing in and goes on only once it is set up; then their session is renewed into a
/// full one.
/// </summary>
/// <param name="account">The account of the user.</param>
/// <param name="session">The user of the application.</param>
public sealed class TwoFactorSetupViewModel(UserAccount account, UserSession session) : ViewModel
{
    // The number of digits of a code of the authenticator app.
    private const int CodeLength = 6;

    // The otpauth link that opens the authenticator app with the key.
    private string? _authenticatorUri;

    /// <summary>Gets a value indicating whether the school requires the code of the user before anything else.</summary>
    public bool IsRequired
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(Lead));
        }
    }

    /// <summary>Gets the line under the title: why the code is set up and how.</summary>
    public string Lead => IsRequired ? AppTexts.Get("TwoFactor.RequiredLead") : AppTexts.Get("TwoFactor.Lead");

    /// <summary>Gets the key for typing into the authenticator app, in groups of four letters.</summary>
    public string Key
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets a value indicating whether the key was copied.</summary>
    public bool IsKeyCopied
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets or sets the code of the authenticator app; its sixth digit sends it.</summary>
    public string Code
    {
        get;
        set
        {
            var digits = new string((value ?? string.Empty).Where(char.IsAsciiDigit).Take(CodeLength).ToArray());
            if (!SetProperty(ref field, digits))
                return;

            if (digits.Length == CodeLength && !IsBusy)
                ConfirmCommand.Execute(null);
        }
    } = string.Empty;

    /// <summary>Gets the recovery codes once the code is on.</summary>
    public ObservableCollection<string> RecoveryCodes { get; } = [];

    /// <summary>Gets a value indicating whether the key is being set up, before the code is on.</summary>
    public bool IsSettingUp
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the code is on and the recovery codes are shown.</summary>
    public bool HasCodes
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets or sets a value indicating whether the user has kept the recovery codes.</summary>
    public bool AreCodesKept
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
                DoneCommand.ChangeCanExecute();
        }
    }

    /// <summary>Gets a message: why something failed, or that the code was already on.</summary>
    public string? Message
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the page reads or sends something.</summary>
    public bool IsBusy
    {
        get;
        private set
        {
            if (!SetProperty(ref field, value))
                return;

            ConfirmCommand.ChangeCanExecute();
            DoneCommand.ChangeCanExecute();
            SignOutCommand.ChangeCanExecute();
        }
    }

    /// <summary>Gets the command that opens the authenticator app with the key.</summary>
    public Command OpenAuthenticatorCommand => field ??= new Command(async () => await OpenAuthenticatorAsync());

    /// <summary>Gets the command that copies the key.</summary>
    public Command CopyKeyCommand => field ??= new Command(async () => await CopyKeyAsync());

    /// <summary>Gets the command that confirms the first code of the app.</summary>
    public Command ConfirmCommand => field ??= new Command(async () => await ConfirmAsync(), () => !IsBusy);

    /// <summary>Gets the command that shares the recovery codes, such as to a password manager or a note.</summary>
    public Command ShareCodesCommand => field ??= new Command(async () => await RecoveryCodeSharing.ShareAsync(RecoveryCodes));

    /// <summary>Gets the command that ends the setup once the codes are kept.</summary>
    public Command DoneCommand => field ??= new Command(async () => await FinishAsync(), () => AreCodesKept && !IsBusy);

    /// <summary>Gets the command that signs out, so that a user who must set up the code is not held on this page.</summary>
    public Command SignOutCommand => field ??= new Command(async () => await SignOutAsync(), () => !IsBusy);

    /// <summary>Reads whether the code is on and, if not, gives a new key for the app.</summary>
    /// <returns>A task that completes when the page is ready.</returns>
    public async Task LoadAsync()
    {
        if (HasCodes || IsSettingUp)
            return;

        IsBusy = true;
        Message = null;
        try
        {
            var status = await account.GetTwoFactorAsync(CancellationToken.None);
            IsRequired = status.MustSetUp == true;
            if (status.Enabled == true)
            {
                Message = AppTexts.Get("TwoFactor.AlreadyOn");

                return;
            }

            var key = await account.StartTwoFactorSetupAsync(CancellationToken.None);
            _authenticatorUri = key.AuthenticatorUri;
            Key = string.Join(' ', (key.Key ?? string.Empty).Chunk(4).Select(group => new string(group)));
            IsSettingUp = true;
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException
            or InvalidOperationException)
        {
            Message = ProblemTexts.Of(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task OpenAuthenticatorAsync()
    {
        Message = null;
        if (!Uri.TryCreate(_authenticatorUri, UriKind.Absolute, out var link) || !await Launcher.Default.TryOpenAsync(link))
            Message = AppTexts.Get("TwoFactor.NoAuthenticator");
    }

    private async Task CopyKeyAsync()
    {
        await Clipboard.Default.SetTextAsync(Key.Replace(" ", string.Empty, StringComparison.Ordinal));
        IsKeyCopied = true;
    }

    private async Task ConfirmAsync()
    {
        if (Code.Length != CodeLength)
        {
            Message = AppTexts.Get("TwoFactor.CodeMissing");

            return;
        }

        IsBusy = true;
        Message = null;
        try
        {
            var codes = await account.EnableTwoFactorAsync(Code, CancellationToken.None);
            RecoveryCodes.Clear();
            foreach (var code in codes)
                RecoveryCodes.Add(code);

            IsSettingUp = false;
            HasCodes = true;
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Message = ProblemTexts.Of(exception);
            Code = string.Empty;
        }
        finally
        {
            IsBusy = false;
        }
    }

    // A session that only let the user set up the code is renewed into a full one; then the application opens as usual.
    private async Task FinishAsync()
    {
        if (!IsRequired)
        {
            await Shell.Current.GoToAsync("..");

            return;
        }

        IsBusy = true;
        Message = null;
        try
        {
            var profile = await session.RenewAsync(CancellationToken.None);
            await Routes.GoToAsync(Routes.AfterSignIn(false, profile.SignatureAgreementToAccept is not null));
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException
            or InvalidOperationException)
        {
            Message = ProblemTexts.Of(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task SignOutAsync()
    {
        IsBusy = true;
        try
        {
            await session.SignOutAsync(CancellationToken.None);
            await Routes.GoToAsync(Routes.SignIn);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
