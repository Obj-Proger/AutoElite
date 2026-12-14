using AutoElite.API.Common;
using AutoElite.Application.PrivacyPolicies;
using AutoElite.Application.PrivacyPolicies.GetPrivacyPolicy;
using AutoElite.Application.Settings;
using AutoElite.Application.Settings.GetPublicSchool;
using Microsoft.AspNetCore.Mvc;

namespace AutoElite.API.Controllers;

/// <summary>
/// What the public website of the school shows to anyone, without signing in: the school with its branches and courses,
/// and the privacy policy the request form asks consent to.
/// </summary>
/// <param name="dispatcher">The dispatcher of commands and queries.</param>
[Route(ApiRoutes.Prefix + "/public")]
public sealed class PublicController(IDispatcher dispatcher) : ApiControllerBase
{
    /// <summary>Reads the school: its profile, the active branches and the courses on offer.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The school.</returns>
    [HttpGet("school")]
    [ProducesResponseType<PublicSchoolDetails>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSchool(CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetPublicSchoolQuery(), cancellationToken));

    /// <summary>Reads the current version of the privacy policy.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The policy, or 404 while the school has published none.</returns>
    [HttpGet("privacy-policy")]
    [ProducesResponseType<PrivacyPolicyDetails>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> GetPrivacyPolicy(CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetPrivacyPolicyQuery(), cancellationToken));
}
