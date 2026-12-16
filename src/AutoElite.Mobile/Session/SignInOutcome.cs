namespace AutoElite.Mobile.Session;

/// <summary>How signing in ended.</summary>
public enum SignInOutcome
{
    /// <summary>The user is signed in.</summary>
    SignedIn,

    /// <summary>The password was right; the code from the authenticator app or a recovery code must follow.</summary>
    CodeRequired,

    /// <summary>Sign-in is closed for a while after too many wrong passwords or codes.</summary>
    LockedOut,

    /// <summary>The code from the authenticator app or the recovery code is wrong; the user may try again.</summary>
    WrongCode,

    /// <summary>The sign-in waited too long for its code and starts again from the password.</summary>
    CodeExpired,

    /// <summary>The email address or the password is wrong.</summary>
    WrongCredentials,

    /// <summary>The account is locked for a while after wrong passwords, not confirmed or deactivated.</summary>
    Blocked,

    /// <summary>The API limits the attempts to sign in; the user tries again later.</summary>
    TooManyAttempts,

    /// <summary>The API of the school could not be reached.</summary>
    Unreachable,

    /// <summary>The user holds no role in the school that the application is for.</summary>
    NotForThisApp,

    /// <summary>The API failed otherwise.</summary>
    Failed
}
