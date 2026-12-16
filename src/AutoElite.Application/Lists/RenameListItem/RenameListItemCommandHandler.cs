namespace AutoElite.Application.Lists.RenameListItem;

/// <summary>Renames the item unless another item of its list already has the name.</summary>
internal sealed class RenameListItemCommandHandler(IListItemRepository repository) : ICommandHandler<RenameListItemCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(RenameListItemCommand command, CancellationToken cancellationToken)
    {
        var itemResult = await repository.LoadAsync(command.List, command.ItemId, cancellationToken);
        if (itemResult.IsFailure)
            return itemResult;

        if (!string.IsNullOrWhiteSpace(command.Name))
        {
            var items = await repository.GetListAsync(command.List, cancellationToken);
            if (ListItemNames.IsTaken(items, command.Name, command.ItemId))
                return Result.Failure(ApplicationErrors.Lists.NameTaken);
        }

        return itemResult.Value.Rename(command.Name);
    }
}
