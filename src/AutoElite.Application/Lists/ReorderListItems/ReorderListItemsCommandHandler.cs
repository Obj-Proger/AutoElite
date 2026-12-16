namespace AutoElite.Application.Lists.ReorderListItems;

/// <summary>Numbers the items from 1 in the given order, which must name every item of the list.</summary>
internal sealed class ReorderListItemsCommandHandler(IListItemRepository repository) : ICommandHandler<ReorderListItemsCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(ReorderListItemsCommand command, CancellationToken cancellationToken)
    {
        var items = (await repository.GetListAsync(command.List, cancellationToken)).ToDictionary(item => item.Id);
        if (items.Count != command.ItemIds.Count || !command.ItemIds.All(items.ContainsKey))
            return Result.Failure(ApplicationErrors.Lists.OrderMismatch);

        for (var position = 0; position < command.ItemIds.Count; position++)
            items[command.ItemIds[position]].MoveTo(position + 1);

        return Result.Success();
    }
}
