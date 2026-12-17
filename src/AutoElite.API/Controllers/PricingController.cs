using AutoElite.API.Common;
using AutoElite.Application.Pricing;
using AutoElite.Application.Pricing.GetPricingCatalogs;
using AutoElite.Application.Pricing.SaveAdditionalService;
using AutoElite.Application.Pricing.SaveDiscount;
using AutoElite.Application.Pricing.SaveScheduleTemplate;
using AutoElite.Application.Pricing.SetAdditionalServiceHidden;
using AutoElite.Application.Pricing.SetDiscountHidden;
using AutoElite.Application.Pricing.SetScheduleTemplateHidden;
using Microsoft.AspNetCore.Mvc;

namespace AutoElite.API.Controllers;

/// <summary>
/// The catalogs a contract is priced from: discounts, additional services and payment schedule templates. Managers
/// read what is offered; administrators keep the catalogs. Nothing is deleted: an entry no longer offered is hidden, so
/// contracts that use it keep it.
/// </summary>
/// <param name="dispatcher">The dispatcher of commands and queries.</param>
[Route(ApiRoutes.Prefix + "/pricing")]
public sealed class PricingController(IDispatcher dispatcher) : ApiControllerBase
{
    /// <summary>Reads the catalogs; hidden entries only for an administrator who asks for them.</summary>
    /// <param name="includeHidden">Whether to include the entries no longer offered.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The discounts, the services and the templates.</returns>
    [HttpGet]
    [ProducesResponseType<PricingCatalogs>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCatalogs(bool includeHidden = false, CancellationToken cancellationToken = default) =>
        Respond(await dispatcher.Send(new GetPricingCatalogsQuery(includeHidden), cancellationToken));

    /// <summary>Adds a discount to the catalog.</summary>
    /// <param name="command">The discount.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The identifier of the discount.</returns>
    [HttpPost("discounts")]
    [ProducesResponseType<CreatedResource>(StatusCodes.Status201Created)]
    public async Task<IActionResult> AddDiscount(SaveDiscountCommand command, CancellationToken cancellationToken) =>
        RespondCreatedIn(await dispatcher.Send(command with { DiscountId = null }, cancellationToken), nameof(GetCatalogs), new { });

    /// <summary>Changes a discount; contracts that have it keep it as it was given.</summary>
    /// <param name="discountId">The discount; it takes the place of the one in the body.</param>
    /// <param name="command">The discount.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("discounts/{discountId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> UpdateDiscount(Guid discountId, SaveDiscountCommand command, CancellationToken cancellationToken) =>
        Respond((Result)await dispatcher.Send(command with { DiscountId = discountId }, cancellationToken));

    /// <summary>Hides a discount from new contracts, or offers it again.</summary>
    /// <param name="discountId">The discount; it takes the place of the one in the body.</param>
    /// <param name="command">Whether it is hidden.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("discounts/{discountId:guid}/hidden")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> SetDiscountHidden(
        Guid discountId, SetDiscountHiddenCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { DiscountId = discountId }, cancellationToken));

    /// <summary>Adds an additional service to the catalog.</summary>
    /// <param name="command">The service.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The identifier of the service.</returns>
    [HttpPost("services")]
    [ProducesResponseType<CreatedResource>(StatusCodes.Status201Created)]
    public async Task<IActionResult> AddService(SaveAdditionalServiceCommand command, CancellationToken cancellationToken) =>
        RespondCreatedIn(await dispatcher.Send(command with { ServiceId = null }, cancellationToken), nameof(GetCatalogs), new { });

    /// <summary>Changes an additional service; contracts that have it keep its name and price as they were.</summary>
    /// <param name="serviceId">The service; it takes the place of the one in the body.</param>
    /// <param name="command">The service.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("services/{serviceId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> UpdateService(
        Guid serviceId, SaveAdditionalServiceCommand command, CancellationToken cancellationToken) =>
        Respond((Result)await dispatcher.Send(command with { ServiceId = serviceId }, cancellationToken));

    /// <summary>Hides an additional service from new contracts, or offers it again.</summary>
    /// <param name="serviceId">The service; it takes the place of the one in the body.</param>
    /// <param name="command">Whether it is hidden.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("services/{serviceId:guid}/hidden")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> SetServiceHidden(
        Guid serviceId, SetAdditionalServiceHiddenCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { ServiceId = serviceId }, cancellationToken));

    /// <summary>Adds a payment schedule template to the end of the catalog.</summary>
    /// <param name="command">The template.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The identifier of the template.</returns>
    [HttpPost("schedule-templates")]
    [ProducesResponseType<CreatedResource>(StatusCodes.Status201Created)]
    public async Task<IActionResult> AddScheduleTemplate(SaveScheduleTemplateCommand command, CancellationToken cancellationToken) =>
        RespondCreatedIn(await dispatcher.Send(command with { TemplateId = null }, cancellationToken), nameof(GetCatalogs), new { });

    /// <summary>Changes a payment schedule template; schedules made from it stay as they are.</summary>
    /// <param name="templateId">The template; it takes the place of the one in the body.</param>
    /// <param name="command">The template.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("schedule-templates/{templateId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> UpdateScheduleTemplate(
        Guid templateId, SaveScheduleTemplateCommand command, CancellationToken cancellationToken) =>
        Respond((Result)await dispatcher.Send(command with { TemplateId = templateId }, cancellationToken));

    /// <summary>Hides a payment schedule template from new contracts, or offers it again.</summary>
    /// <param name="templateId">The template; it takes the place of the one in the body.</param>
    /// <param name="command">Whether it is hidden.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("schedule-templates/{templateId:guid}/hidden")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> SetScheduleTemplateHidden(
        Guid templateId, SetScheduleTemplateHiddenCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { TemplateId = templateId }, cancellationToken));
}
