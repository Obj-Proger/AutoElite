using AutoElite.API.Common;
using AutoElite.Application.Lists;
using AutoElite.Application.Lists.AddListItem;
using AutoElite.Application.Lists.DeleteListItem;
using AutoElite.Application.Lists.GetListItems;
using AutoElite.Application.Lists.GetListOptions;
using AutoElite.Application.Lists.GetSchoolLists;
using AutoElite.Application.Lists.HideListItem;
using AutoElite.Application.Lists.RenameListItem;
using AutoElite.Application.Lists.ReorderListItems;
using AutoElite.Application.Lists.ShowListItem;
using Microsoft.AspNetCore.Mvc;

namespace AutoElite.API.Controllers;

/// <summary>
/// The school's lists, such as where leads come from: every signed-in user reads the items forms offer, and
/// administrators edit the lists.
/// </summary>
/// <param name="dispatcher">The dispatcher of commands and queries.</param>
[Route(ApiRoutes.Prefix + "/lists")]
public sealed class ListsController(IDispatcher dispatcher) : ApiControllerBase
{
    /// <summary>Reads an overview of the lists.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>Every list with the number of its items.</returns>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<SchoolListSummary>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetLists(CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetSchoolListsQuery(), cancellationToken));

    /// <summary>Reads the items of a list for editing.</summary>
    /// <param name="list">The list.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The items in their order, hidden ones included.</returns>
    [HttpGet("{list}")]
    [ProducesResponseType<IReadOnlyList<ListItemDetails>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetItems(SchoolList list, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetListItemsQuery(list), cancellationToken));

    /// <summary>Reads the items of a list that forms and filters offer.</summary>
    /// <param name="list">The list.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The items in their order; hidden ones are marked, for filters.</returns>
    [HttpGet("{list}/options")]
    [ProducesResponseType<IReadOnlyList<ListItemOption>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetOptions(SchoolList list, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetListOptionsQuery(list), cancellationToken));

    /// <summary>Adds an item in the school's own words at the end of a list.</summary>
    /// <param name="list">The list; it takes the place of the one in the body.</param>
    /// <param name="command">The name.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The identifier of the item.</returns>
    [HttpPost("{list}/items")]
    [ProducesResponseType<CreatedResource>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> AddItem(SchoolList list, AddListItemCommand command, CancellationToken cancellationToken) =>
        RespondCreatedIn(await dispatcher.Send(command with { List = list }, cancellationToken), nameof(GetItems), new { list });

    /// <summary>Renames an item; a built-in item given no name returns to its translated name.</summary>
    /// <param name="list">The list.</param>
    /// <param name="itemId">The item; it takes the place of the one in the body.</param>
    /// <param name="command">The new name.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("{list}/items/{itemId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> RenameItem(
        SchoolList list, Guid itemId, RenameListItemCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { List = list, ItemId = itemId }, cancellationToken));

    /// <summary>Stops offering an item for new records; the records that use it keep it.</summary>
    /// <param name="list">The list.</param>
    /// <param name="itemId">The item.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPost("{list}/items/{itemId:guid}/hide")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> HideItem(SchoolList list, Guid itemId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new HideListItemCommand(list, itemId), cancellationToken));

    /// <summary>Offers a hidden item for new records again.</summary>
    /// <param name="list">The list.</param>
    /// <param name="itemId">The item.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPost("{list}/items/{itemId:guid}/show")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> ShowItem(SchoolList list, Guid itemId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new ShowListItemCommand(list, itemId), cancellationToken));

    /// <summary>Deletes an item that no record uses.</summary>
    /// <param name="list">The list.</param>
    /// <param name="itemId">The item.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpDelete("{list}/items/{itemId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> DeleteItem(SchoolList list, Guid itemId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new DeleteListItemCommand(list, itemId), cancellationToken));

    /// <summary>Puts the items of a list in a new order.</summary>
    /// <param name="list">The list; it takes the place of the one in the body.</param>
    /// <param name="command">Every item of the list in the new order.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("{list}/order")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ReorderItems(SchoolList list, ReorderListItemsCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { List = list }, cancellationToken));
}
