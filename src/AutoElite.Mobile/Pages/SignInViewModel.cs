using System.Globalization;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Session;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// Signing in step by step: the email address and the password; then, for a user who signs in with a code, the six
/// digits of the authenticator app, or one of the recovery codes; or the notice that sign-in is closed for a while after
/// too many wrong attempts. Going back to change the school is offered at the first step.
/// </summary>
public sealed class SignInViewModel : ViewModel
{
    // The number of digits of a code of the authenticator app.
    private const int CodeLength = 6;

    private readonly UserSession _session;
    private readonly TimeProvider _time;

    // The challenge of the step that asked for the code, and the email address the sign-in started with.
    private string? _challenge;
    private string _signInEmail = string.Empty;

    /// <summary>Initializes a new instance of the <see cref="SignInViewModel"/> class.</summary>
    /// <param name="session">The user of the application.</param>
    /// <param name="time">The clock.</param>
    public SignInViewModel(UserSession session, TimeProvider time)
    {
        _session = session;
        _time = time;
        SignInCommand = new Command(async () => await SignInAsync(), () => !IsBusy);
        SubmitCodeCommand = new Command(async () => await SubmitCodeAsync(), () => !IsBusy);
        UseRecoveryCodeCommand = new Command(() => Show(SignInScreen.Recovery));
        UseAppCodeCommand = new Command(() => Show(SignInScreen.Code));
        OtherAccountCommand = new Command(StartAgain);
        RestorePasswordCommand = new Command(async () => await RestorePasswordAsync(), () => !IsBusy);
        ChangeSchoolCommand = new Command(async () => await ChangeSchoolAsync(), () => !IsBusy);
    }

    /// <summary>The steps of signing in.</summary>
    public enum SignInScreen
    {
        /// <summary>The email address and the password.</summary>
        Password,

        /// <summary>The code of the authenticator app.</summary>
        Code,

        /// <summary>A recovery code in place of the code of the app.</summary>
        Recovery,

        /// <summary>Sign-in is closed for a while.</summary>
        Locked
    }

    /// <summary>Gets the host of the school's API, so that the user sees which school they sign in to.</summary>
    public string School
    {
        get;
        private set => SetProperty(ref field, value);
    } = ApiAddress.Current.Host;

    /// <summary>Gets the step the user is at.</summary>
    public SignInScreen Screen
    {
        get;
        private set
        {
            if (!SetProperty(ref field, value))
                return;

            OnPropertyChanged(nameof(IsPasswordStep));
            OnPropertyChanged(nameof(IsCodeStep));
            OnPropertyChanged(nameof(IsRecoveryStep));
            OnPropertyChanged(nameof(IsLockedStep));
            OnPropertyChanged(nameof(IsSecondStep));
        }
    }

    /// <summary>Gets a value indicating whether the user types the email address and the password.</summary>
    public bool IsPasswordStep => Screen == SignInScreen.Password;

    /// <summary>Gets a value indicating whether the user types the code of the authenticator app.</summary>
    public bool IsCodeStep => Screen == SignInScreen.Code;

    /// <summary>Gets a value indicating whether the user types a recovery code.</summary>
    public bool IsRecoveryStep => Screen == SignInScreen.Recovery;

    /// <summary>Gets a value indicating whether a code of either kind is asked for.</summary>
    public bool IsSecondStep => Screen is SignInScreen.Code or SignInScreen.Recovery;

    /// <summary>Gets a value indicating whether sign-in is closed for a while.</summary>
    public bool IsLockedStep => Screen == SignInScreen.Locked;

    /// <summary>Gets or sets the email address.</summary>
    public string Email
    {
        get;
        set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets or sets the password, which is kept only until the user is signed in.</summary>
    public string Password
    {
        get;
        set => SetProperty(ref field, value);
    } = string.Empty;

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
                SubmitCodeCommand.Execute(null);
        }
    } = string.Empty;

    /// <summary>Gets or sets the recovery code.</summary>
    public string RecoveryCode
    {
        get;
        set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets or sets a value indicating whether this phone is spared the code for a while.</summary>
    public bool RememberDevice
    {
        get;
        set => SetProperty(ref field, value);
    }

    /// <summary>Gets for how many days the phone may be spared the code; 0 when the school does not allow it.</summary>
    public int TrustedDeviceDays
    {
        get;
        private set
        {
            if (!SetProperty(ref field, value))
                return;

            OnPropertyChanged(nameof(CanRememberDevice));
            OnPropertyChanged(nameof(RememberDeviceText));
        }
    }

    /// <summary>Gets a value indicating whether the school lets the phone be spared the code.</summary>
    public bool CanRememberDevice => TrustedDeviceDays > 0;

    /// <summary>Gets the caption of the choice to spare the phone the code, with for how long.</summary>
    public string RememberDeviceText => AppTexts.Format("SignIn.RememberDevice", AppCounts.Days(TrustedDeviceDays));

    /// <summary>Gets until when and for how long sign-in is closed.</summary>
    public string LockedText
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets why the last step failed, or <see langword="null"/>.</summary>
    public string? Error
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasError));
        }
    }

    /// <summary>Gets a value indicating whether the last step failed.</summary>
    public bool HasError => Error is not null;

    /// <summary>Gets what was done for the user, such as the link sent to set a new password, or <see langword="null"/>.</summary>
    public string? Notice
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether a step is being sent.</summary>
    public bool IsBusy
    {
        get;
        private set
        {
            if (!SetProperty(ref field, value))
                return;

            SignInCommand.ChangeCanExecute();
            SubmitCodeCommand.ChangeCanExecute();
            RestorePasswordCommand.ChangeCanExecute();
            ChangeSchoolCommand.ChangeCanExecute();
        }
    }

    /// <summary>Gets the command that sends the email address and the password.</summary>
    public Command SignInCommand { get; }

    /// <summary>Gets the command that sends the code of the app or the recovery code.</summary>
    public Command SubmitCodeCommand { get; }

    /// <summary>Gets the command that asks for a recovery code in place of the code of the app.</summary>
    public Command UseRecoveryCodeCommand { get; }

    /// <summary>Gets the command that asks for the code of the app again.</summary>
    public Command UseAppCodeCommand { get; }

    /// <summary>Gets the command that starts again with another email address.</summary>
    public Command OtherAccountCommand { get; }

    /// <summary>Gets the command that emails a link to set a new password.</summary>
    public Command RestorePasswordCommand { get; }

    /// <summary>Gets the command that goes back to the address of the school.</summary>
    public Command ChangeSchoolCommand { get; }

    /// <summary>Shows the school the user signs in to, which may have changed since the page was created.</summary>
    public void Refresh() => School = ApiAddress.Current.Host;

    private async Task SignInAsync()
    {
        if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrEmpty(Password))
        {
            Error = AppTexts.Get("SignIn.Missing");

            return;
        }

        _signInEmail = Email.Trim();
        await SendAsync(() => _session.SignInAsync(_signInEmail, Password, CancellationToken.None));
    }

    private async Task SubmitCodeAsync()
    {
        var code = IsRecoveryStep ? RecoveryCode.Trim() : Code;
        if (_challenge is not { } challenge || (IsRecoveryStep ? code.Length == 0 : code.Length != CodeLength))
        {
            Error = AppTexts.Get("SignIn.MissingCode");

            return;
        }

        await SendAsync(() => _session.CompleteSignInAsync(
            _signInEmail, challenge, code, RememberDevice && CanRememberDevice, CancellationToken.None));
    }

    // Sends a step and shows the next one, or why it failed.
    private async Task SendAsync(Func<Task<SignInResult>> send)
    {
        Error = null;
        IsBusy = true;
        try
        {
            var result = await send();
            switch (result.Outcome)
            {
                case SignInOutcome.SignedIn:
                    Password = string.Empty;
                    StartAgain();
                    await Routes.GoToAsync(Routes.AfterSignIn(result.MustSetUpTwoFactor, result.HasAgreementToAccept));
                    return;
                case SignInOutcome.CodeRequired:
                    _challenge = result.Challenge;
                    TrustedDeviceDays = result.TrustedDeviceDays;
                    Code = RecoveryCode = string.Empty;
                    Show(SignInScreen.Code);
                    return;
                case SignInOutcome.LockedOut:
                    LockedText = LockedTextOf(result.LockedUntil);
                    Password = string.Empty;
                    Show(SignInScreen.Locked);
                    return;
                case SignInOutcome.WrongCode:
                    Code = RecoveryCode = string.Empty;
                    break;
                case SignInOutcome.CodeExpired:
                    StartAgain();
                    break;
            }

            Error = ProblemOf(result.Outcome);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task RestorePasswordAsync()
    {
        Error = Notice = null;
        IsBusy = true;
        try
        {
            await _session.RequestPasswordResetAsync(_signInEmail, CancellationToken.None);
            Notice = AppTexts.Format("SignIn.ResetSent", _signInEmail);
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Error = ProblemTexts.Of(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static string ProblemOf(SignInOutcome outcome) => outcome switch
    {
        SignInOutcome.WrongCredentials => AppTexts.Get("SignIn.WrongCredentials"),
        SignInOutcome.WrongCode => AppTexts.Get("SignIn.WrongCode"),
        SignInOutcome.CodeExpired => AppTexts.Get("SignIn.CodeExpired"),
        SignInOutcome.Blocked => AppTexts.Get("SignIn.Blocked"),
        SignInOutcome.TooManyAttempts => AppTexts.Get("SignIn.TooManyAttempts"),
        SignInOutcome.Unreachable => AppTexts.Get("SignIn.Unreachable"),
        SignInOutcome.NotForThisApp => AppTexts.Get("SignIn.NotForThisApp"),
        _ => AppTexts.Get("SignIn.Failed")
    };

    // The time sign-in opens again, in the time zone of the phone, and how long that is from now.
    private string LockedTextOf(DateTimeOffset? lockedUntil)
    {
        if (lockedUntil is not { } until)
            return AppTexts.Get("SignIn.LockedForAWhile");

        var local = TimeZoneInfo.ConvertTime(until, _time.LocalTimeZone);
        var minutes = Math.Max(1, (int)Math.Ceiling((until - _time.GetUtcNow()).TotalMinutes));

        return AppTexts.Format("SignIn.LockedUntil", local.ToString("t", CultureInfo.CurrentCulture), AppCounts.Minutes(minutes));
    }

    private void Show(SignInScreen screen)
    {
        Error = Notice = null;
        Screen = screen;
    }

    // Back to the email address and the password, forgetting the step that asked for a code.
    private void StartAgain()
    {
        _challenge = null;
        Code = RecoveryCode = string.Empty;
        RememberDevice = false;
        Show(SignInScreen.Password);
    }

    private async Task ChangeSchoolAsync()
    {
        IsBusy = true;
        try
        {
            await _session.ChangeSchoolAsync(CancellationToken.None);
            Error = null;
            await Routes.GoToAsync(Routes.School);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
