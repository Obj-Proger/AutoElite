using AutoElite.API.Common;
using AutoElite.Application.Leads;
using AutoElite.Application.Leads.GetMyLeadWorkload;
using AutoElite.Application.SignatureAgreements;
using AutoElite.Application.SignatureAgreements.AcceptSignatureAgreement;
using AutoElite.Application.SignatureAgreements.GetSignatureAgreement;
using AutoElite.Application.Users;
using AutoElite.Application.Users.Authentication;
using AutoElite.Application.Users.ChangePassword;
using AutoElite.Application.Users.EndMyOtherSessions;
using AutoElite.Application.Users.EndMySession;
using AutoElite.Application.Users.GetMyProfile;
using AutoElite.Application.Users.GetMySessions;
using AutoElite.Application.Users.RemoveMyPhoto;
using AutoElite.Application.Users.RequestEmailChange;
using AutoElite.Application.Users.Sessions;
using AutoElite.Application.Users.SetMyPhoto;
using AutoElite.Application.Users.TwoFactor;
using AutoElite.Application.Users.UpdateMyProfile;
using Microsoft.AspNetCore.Mvc;

namespace AutoElite.API.Controllers;

/// <summary>The signed-in user's own profile, password, email address and photo (FR-1.7).</summary>
/// <param name="dispatcher">The dispatcher of commands and queries.</param>
[Route(ApiRoutes.Prefix + "/me")]
public sealed class MeController(IDispatcher dispatcher) : ApiControllerBase
{
    /// <summary>Reads the profile of the signed-in user.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The profile.</returns>
    [HttpGet]
    [ProducesResponseType<UserProfile>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetProfile(CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetMyProfileQuery(), cancellationToken));

    /// <summary>Reads how many leads the signed-in manager works on and how many their limit allows.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The leads in progress and the limit.</returns>
    [HttpGet("lead-workload")]
    [ProducesResponseType<LeadWorkload>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetLeadWorkload(CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetMyLeadWorkloadQuery(), cancellationToken));

    /// <summary>Changes the name, the phone and the language of the signed-in user.</summary>
    /// <param name="command">The name, the phone and the language.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateProfile(UpdateMyProfileCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command, cancellationToken));

    /// <summary>
    /// Changes the password. All sessions end, on every device, and the caller gets the tokens of a new session.
    /// </summary>
    /// <param name="command">The current and the new password.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The tokens of the new session.</returns>
    [HttpPost("password")]
    [ProducesResponseType<AuthTokens>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ChangePassword(ChangePasswordCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command, cancellationToken));

    /// <summary>
    /// Starts changing the email address: a confirmation link is sent to the new address, and the current one stays
    /// the sign-in name until the link is followed.
    /// </summary>
    /// <param name="command">The new address and the current password.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPost("email")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> RequestEmailChange(RequestEmailChangeCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command, cancellationToken));

    /// <summary>Makes one of the user's documents, a JPEG, PNG or WebP image, the profile photo.</summary>
    /// <param name="command">The document with the photo.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("photo")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> SetPhoto(SetMyPhotoCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command, cancellationToken));

    /// <summary>Removes the profile photo; the document stays among the user's documents.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpDelete("photo")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RemovePhoto(CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new RemoveMyPhotoCommand(), cancellationToken));

    /// <summary>Lists the devices the user is signed in on, this one first.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The active sessions.</returns>
    [HttpGet("sessions")]
    [ProducesResponseType<IReadOnlyList<SessionDetails>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSessions(CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetMySessionsQuery(), cancellationToken));

    /// <summary>Ends a session of the user on another device, which has to sign in again.</summary>
    /// <param name="sessionId">The identifier of the session.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpDelete("sessions/{sessionId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> EndSession(Guid sessionId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new EndMySessionCommand(sessionId), cancellationToken));

    /// <summary>Ends every session of the user except the one of this device.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpDelete("sessions")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> EndOtherSessions(CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new EndMyOtherSessionsCommand(), cancellationToken));

    /// <summary>
    /// Reads whether the user signs in with a code from an authenticator app, whether the school requires it of them and
    /// how many sign-ins without it are left.
    /// </summary>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The state of sign-in with a code.</returns>
    [HttpGet("two-factor")]
    [ProducesResponseType<TwoFactorStatus>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTwoFactor(CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetMyTwoFactorQuery(), cancellationToken));

    /// <summary>
    /// Starts connecting an authenticator app: answers a new key and the link for the QR code. Sign-in does not ask for
    /// a code until a code from the app confirms it.
    /// </summary>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The key and the link.</returns>
    [HttpPost("two-factor/setup")]
    [ProducesResponseType<TwoFactorSetupKey>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> StartTwoFactorSetup(CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new StartTwoFactorSetupCommand(), cancellationToken));

    /// <summary>
    /// Confirms the app with a code from it and turns sign-in with a code on. The client renews its session afterwards.
    /// </summary>
    /// <param name="command">The code from the app.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The recovery codes, shown once.</returns>
    [HttpPost("two-factor")]
    [ProducesResponseType<RecoveryCodes>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> EnableTwoFactor(EnableTwoFactorCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command, cancellationToken));

    /// <summary>Issues new recovery codes after a code from the app; the earlier ones stop working.</summary>
    /// <param name="command">The code from the app.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The recovery codes, shown once.</returns>
    [HttpPost("two-factor/recovery-codes")]
    [ProducesResponseType<RecoveryCodes>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> RenewRecoveryCodes(RenewRecoveryCodesCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command, cancellationToken));

    /// <summary>
    /// Turns sign-in with a code off after a code from the app, when the school does not require it; the devices marked
    /// as the user's own are forgotten.
    /// </summary>
    /// <param name="command">The code from the app.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPost("two-factor/disable")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> DisableTwoFactor(DisableTwoFactorCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command, cancellationToken));

    /// <summary>Reads the agreement on the electronic signature in force, and whether the user accepted it.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The edition in force with the time the user accepted it, if they did.</returns>
    [HttpGet("signature-agreement")]
    [ProducesResponseType<MySignatureAgreement>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> GetSignatureAgreement(CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetSignatureAgreementQuery(), cancellationToken));

    /// <summary>
    /// Accepts the edition of the agreement the user read; the time, the address and the device are recorded with it.
    /// </summary>
    /// <param name="command">The number of the edition read.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPost("signature-agreement")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> AcceptSignatureAgreement(
        AcceptSignatureAgreementCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command, cancellationToken));
}
