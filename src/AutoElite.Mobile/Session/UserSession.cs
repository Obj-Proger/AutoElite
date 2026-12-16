using AutoElite.Client;
using AutoElite.Client.Api;
using AutoElite.Client.Api.Models;
using AutoElite.Client.Authentication;
using AutoElite.Client.Offline;
using AutoElite.Client.Realtime;
using AutoElite.Mobile.Schedule;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Session;

/// <summary>
/// The user of the application on the device: signing in, which makes the offline data theirs, their profile, read
/// from the API or from the device, signing out, which forgets the offline data, and changing the school.
/// </summary>
/// <param name="sessions">The session of the signed-in user.</param>
/// <param name="offline">The offline database.</param>
/// <param name="cache">What the user last read.</param>
/// <param name="queue">The actions that wait to be sent.</param>
/// <param name="createApi">Creates the client of the API.</param>
/// <param name="realtime">The connection to the hub of the API, closed when the user signs out.</param>
/// <param name="push">The push notifications of the device, stopped when the user signs out.</param>
public sealed class UserSession(
    AuthSessionManager sessions,
    OfflineDatabase offline,
    OfflineCache cache,
    OfflineQueue queue,
    Func<AutoEliteApiClient> createApi,
    RealtimeConnection realtime,
    PushRegistration push)
{
    private const string ProfileKey = "me";

    /// <summary>Tells whether the user is signed in.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns><see langword="true"/> when the user is signed in.</returns>
    public Task<bool> IsSignedInAsync(CancellationToken cancellationToken) => sessions.IsSignedInAsync(cancellationToken);

    /// <summary>
    /// Signs in a student, an instructor, a manager or an administrator with the email address and the password. When the
    /// password was right the code from the authenticator app may have to follow (<see cref="CompleteSignInAsync"/>);
    /// once the session has started, the offline data on the device becomes the user's, and a user who holds none of
    /// the roles of the application in the school is signed out again.
    /// </summary>
    /// <param name="email">The email address.</param>
    /// <param name="password">The password.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>Where the sign-in stands.</returns>
    public Task<SignInResult> SignInAsync(string email, string password, CancellationToken cancellationToken) =>
        StepAsync(() => sessions.SignInAsync(email, password, cancellationToken), cancellationToken);

    /// <summary>Completes a sign-in with the code from the authenticator app or a recovery code.</summary>
    /// <param name="email">The email address the sign-in started with.</param>
    /// <param name="challenge">The challenge of the step that asked for the code.</param>
    /// <param name="code">The six digits of the app or a recovery code.</param>
    /// <param name="rememberDevice">Whether this device is spared the code at the next sign-ins.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>Where the sign-in stands.</returns>
    public Task<SignInResult> CompleteSignInAsync(
        string email, string challenge, string code, bool rememberDevice, CancellationToken cancellationToken) =>
        StepAsync(() => sessions.CompleteSignInAsync(email, challenge, code, rememberDevice, cancellationToken), cancellationToken);

    // Sends a step of the sign-in and, once the session has started, reads the profile of the user.
    private async Task<SignInResult> StepAsync(Func<Task<SignInStep>> send, CancellationToken cancellationToken)
    {
        UserProfile? profile;
        try
        {
            var step = await send();
            switch (step.Status)
            {
                case SignInStatus.CodeRequired:
                    return new SignInResult(SignInOutcome.CodeRequired, step.Challenge, TrustedDeviceDays: step.TrustedDeviceDays);
                case SignInStatus.LockedOut:
                    return new SignInResult(SignInOutcome.LockedOut, LockedUntil: step.LockedUntil);
            }

            profile = await createApi().Api.V1.Me.GetAsync(cancellationToken: cancellationToken);
        }
        catch (ApiException exception)
        {
            await sessions.SignOutAsync(cancellationToken);

            return SignInResult.Of(OutcomeOf(exception));
        }
        catch (Exception exception) when (exception is HttpRequestException
            || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            await sessions.SignOutAsync(cancellationToken);

            return SignInResult.Of(SignInOutcome.Unreachable);
        }

        if (profile is not { Id: { } userId, Roles: { } roles }
            || !roles.Exists(role => role is UserRole.Student or UserRole.DrivingInstructor or UserRole.TheoryInstructor
                or UserRole.Manager or UserRole.Administrator))
        {
            await sessions.SignOutAsync(cancellationToken);

            return SignInResult.Of(SignInOutcome.NotForThisApp);
        }

        await offline.ClaimAsync(userId, cancellationToken);

        return new SignInResult(
            SignInOutcome.SignedIn,
            MustSetUpTwoFactor: profile.MustSetUpTwoFactor == true,
            HasAgreementToAccept: profile.SignatureAgreementToAccept is not null);
    }

    // A refused code is told apart from a refused password by the code of the problem the API answered.
    private static SignInOutcome OutcomeOf(ApiException exception) =>
        ApiProblems.CodeOf(exception) switch
        {
            "Account.CodeInvalid" => SignInOutcome.WrongCode,
            "Account.SignInChallengeInvalid" => SignInOutcome.CodeExpired,
            _ => exception.ResponseStatusCode switch
            {
                400 or 401 => SignInOutcome.WrongCredentials,
                403 => SignInOutcome.Blocked,
                429 => SignInOutcome.TooManyAttempts,
                >= 500 => SignInOutcome.Unreachable,
                _ => SignInOutcome.Failed
            }
        };

    /// <summary>
    /// Asks the API to email a link that sets a new password; it answers the same whether or not the address has an
    /// account, so that it tells nobody which addresses do.
    /// </summary>
    /// <param name="email">The email address of the account.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the API has taken the request.</returns>
    public Task RequestPasswordResetAsync(string email, CancellationToken cancellationToken) =>
        createApi().Api.V1.Auth.Password.Forgot.PostAsync(
            new RequestPasswordResetCommand { Email = email }, cancellationToken: cancellationToken);

    /// <summary>
    /// Renews the session at once, as after the user set up the sign-in code: the API then gives a full session in
    /// place of one that let them only set it up. The profile is read again.
    /// </summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The profile of the user, which tells whether a signature agreement waits to be accepted.</returns>
    public async Task<UserProfile> RenewAsync(CancellationToken cancellationToken)
    {
        await sessions.RenewNowAsync(cancellationToken);

        return (await GetProfileAsync(cancellationToken)).Value;
    }

    /// <summary>Reads the profile of the signed-in user from the API or, without a network, from the device.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The profile.</returns>
    public Task<Cached<UserProfile>> GetProfileAsync(CancellationToken cancellationToken) =>
        cache.GetAsync(
            ProfileKey,
            token => createApi().Api.V1.Me.GetAsync(cancellationToken: token),
            UserProfile.CreateFromDiscriminatorValue,
            cancellationToken);

    /// <summary>
    /// Tells whether the user may take an action that the school allows or forbids for each role, so that the
    /// application offers only what works for them; the API checks the same on every request.
    /// </summary>
    /// <param name="permission">The action.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>
    /// Whether the profile, from the API or the device, allows it; <see langword="true"/> when the profile cannot be read,
    /// so that the API decides.
    /// </returns>
    public async Task<bool> HoldsAsync(Permission permission, CancellationToken cancellationToken)
    {
        try
        {
            return Holds((await GetProfileAsync(cancellationToken)).Value, permission);
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException
            or InvalidOperationException)
        {
            return true;
        }
    }

    /// <summary>Tells whether a profile allows an action; the administrator holds every one.</summary>
    /// <param name="profile">The profile of the user.</param>
    /// <param name="permission">The action.</param>
    /// <returns>Whether the user may take the action.</returns>
    public static bool Holds(UserProfile profile, Permission permission)
    {
        ArgumentNullException.ThrowIfNull(profile);

        return profile.Roles?.Contains(UserRole.Administrator) == true || profile.Permissions?.Contains(permission) == true;
    }

    /// <summary>Counts the actions that wait to be sent, which signing out would lose.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The number of actions.</returns>
    public async Task<int> CountWaitingActionsAsync(CancellationToken cancellationToken) =>
        (await queue.ListAsync(cancellationToken)).Count(action => !action.IsRejected);

    /// <summary>
    /// Signs out: stops the push notifications of the device while the user is still signed in, closes the connection
    /// to the hub and forgets the offline data and the files opened.
    /// </summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the user is signed out.</returns>
    public async Task SignOutAsync(CancellationToken cancellationToken)
    {
        await push.UnregisterAsync();
        await realtime.StopAsync(cancellationToken);
        await sessions.SignOutAsync(cancellationToken);
        await offline.ForgetAsync(cancellationToken);
        DocumentFiles.Forget();
    }

    /// <summary>Signs out, forgets the offline data and the address of the school, so that the user gives another one.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the school is forgotten.</returns>
    public async Task ChangeSchoolAsync(CancellationToken cancellationToken)
    {
        await SignOutAsync(cancellationToken);
        ApiAddress.Clear();
    }
}
