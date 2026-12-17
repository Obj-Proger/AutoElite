using AutoElite.API.Common;
using AutoElite.Application.Permissions;
using AutoElite.Application.Permissions.GetRolePermissions;
using AutoElite.Application.Permissions.UpdateRolePermissions;
using AutoElite.Application.PrivacyPolicies.PublishPrivacyPolicy;
using AutoElite.Application.Settings;
using AutoElite.Application.Settings.GetLeadSettings;
using AutoElite.Application.Settings.GetSchoolSettings;
using AutoElite.Application.Settings.GetSignInSettings;
using AutoElite.Application.Settings.GetWebsite;
using AutoElite.Application.Settings.UpdateLeadSettings;
using AutoElite.Application.Settings.UpdateMoneySettings;
using AutoElite.Application.Settings.UpdatePracticeSettings;
using AutoElite.Application.Settings.UpdateSchoolProfile;
using AutoElite.Application.Settings.UpdateSignInSettings;
using AutoElite.Application.SignatureAgreements;
using AutoElite.Application.SignatureAgreements.GetDefaultSignatureAgreement;
using AutoElite.Application.SignatureAgreements.GetSignatureAgreementEditions;
using AutoElite.Application.SignatureAgreements.PublishSignatureAgreement;
using Microsoft.AspNetCore.Mvc;

namespace AutoElite.API.Controllers;

/// <summary>
/// The settings of the school: read by every signed-in user, changed by administrators; where the website of the
/// school is; and what the website says about the school, which administrators change and anyone reads through
/// <see cref="PublicController"/>; and which permissions the school allows each role.
/// </summary>
/// <param name="dispatcher">The dispatcher of commands and queries.</param>
[Route(ApiRoutes.Prefix + "/settings")]
public sealed class SettingsController(IDispatcher dispatcher) : ApiControllerBase
{
    /// <summary>Reads the settings.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The settings.</returns>
    [HttpGet]
    [ProducesResponseType<SchoolSettingsDetails>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSettings(CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetSchoolSettingsQuery(), cancellationToken));

    /// <summary>Reads where the website of the school is, for the links of the mobile application to it.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The address of the website.</returns>
    [HttpGet("website")]
    [ProducesResponseType<WebsiteDetails>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetWebsite(CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetWebsiteQuery(), cancellationToken));

    /// <summary>Changes the section «Contract and money»: the default currency and the ways the school takes money.</summary>
    /// <param name="command">The money settings.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("money")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateMoney(UpdateMoneySettingsCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command, cancellationToken));

    /// <summary>
    /// Reads the section «Leads»: how new leads reach managers, how many leads a manager may have in work and how early
    /// a manager is reminded of a contact.
    /// </summary>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The rules of leads.</returns>
    [HttpGet("leads")]
    [ProducesResponseType<LeadSettingsDetails>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetLeads(CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetLeadSettingsQuery(), cancellationToken));

    /// <summary>Changes the section «Leads»; a manager named in an exception must hold the role.</summary>
    /// <param name="command">The rules of leads.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("leads")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> UpdateLeads(UpdateLeadSettingsCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command, cancellationToken));

    /// <summary>Reads the section «Sign-in security»: who signs in with a code, the lockout, sessions and the access log.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The sign-in rules.</returns>
    [HttpGet("sign-in")]
    [ProducesResponseType<SignInSettingsDetails>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSignIn(CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetSignInSettingsQuery(), cancellationToken));

    /// <summary>
    /// Changes the section «Sign-in security»; the rules hold from the next sign-in, and the administrator always signs
    /// in with a code.
    /// </summary>
    /// <param name="command">The sign-in rules.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("sign-in")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateSignIn(UpdateSignInSettingsCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command, cancellationToken));

    /// <summary>
    /// Changes the section «Practice»: the cancellation notice of students, the lesson reminders, the quality window
    /// and the low rating threshold.
    /// </summary>
    /// <param name="command">The practice settings.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("practice")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdatePractice(UpdatePracticeSettingsCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command, cancellationToken));

    /// <summary>
    /// Changes the section «School profile»: what the public website says about the school, its name, description and
    /// contacts, and the school's time zone.
    /// </summary>
    /// <param name="command">The profile.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("profile")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateProfile(UpdateSchoolProfileCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command, cancellationToken));

    /// <summary>
    /// Publishes a new version of the privacy policy; the website forms ask consent to it from now on, and earlier
    /// consents keep referring to the versions they were given to.
    /// </summary>
    /// <param name="command">The text of the policy.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The number of the new version.</returns>
    [HttpPost("privacy-policy")]
    [ProducesResponseType<int>(StatusCodes.Status200OK)]
    public async Task<IActionResult> PublishPrivacyPolicy(PublishPrivacyPolicyCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command, cancellationToken));

    /// <summary>Reads every edition of the agreement on the electronic signature with how many users accepted it.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The editions, the one in force first, and the number of active users.</returns>
    [HttpGet("signature-agreement")]
    [ProducesResponseType<SignatureAgreementEditions>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSignatureAgreementEditions(CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetSignatureAgreementEditionsQuery(), cancellationToken));

    /// <summary>
    /// Publishes a new edition of the agreement on the electronic signature; every user accepts it at the next sign-in,
    /// and documents signed earlier stay signed under their edition.
    /// </summary>
    /// <param name="command">The text of the agreement.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The number of the new edition.</returns>
    [HttpPost("signature-agreement")]
    [ProducesResponseType<int>(StatusCodes.Status200OK)]
    public async Task<IActionResult> PublishSignatureAgreement(
        PublishSignatureAgreementCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command, cancellationToken));

    /// <summary>Gives the standard text of the agreement with the name of the school, in the caller's language.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The text, for the school to check and publish.</returns>
    [HttpGet("signature-agreement/default")]
    [ProducesResponseType<string>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDefaultSignatureAgreement(CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetDefaultSignatureAgreementQuery(), cancellationToken));

    /// <summary>Reads every permission the school can allow or forbid, with what each role holds now.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The permissions grouped by area, with their roles.</returns>
    [HttpGet("permissions")]
    [ProducesResponseType<RolePermissionMatrix>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRolePermissions(CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetRolePermissionsQuery(), cancellationToken));

    /// <summary>Changes whether roles hold permissions; the pairs not listed keep what they hold.</summary>
    /// <param name="command">The changes.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("permissions")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateRolePermissions(UpdateRolePermissionsCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command, cancellationToken));
}
