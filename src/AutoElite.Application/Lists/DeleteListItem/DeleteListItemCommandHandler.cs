namespace AutoElite.Application.Lists.DeleteListItem;

/// <summary>Deletes the item unless the system needs it or records use it.</summary>
internal sealed class DeleteListItemCommandHandler(IListItemRepository repository) : ICommandHandler<DeleteListItemCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(DeleteListItemCommand command, CancellationToken cancellationToken)
    {
        var itemResult = await repository.LoadAsync(command.List, command.ItemId, cancellationToken);
        if (itemResult.IsFailure)
            return itemResult;

        var item = itemResult.Value;
        if (item.IsSystem)
            return Result.Failure(DomainErrors.ListItem.SystemItem);

        if (await repository.CountUsesAsync(item, cancellationToken) > 0)
            return Result.Failure(ApplicationErrors.Lists.ItemInUse);

        repository.Remove(item);

        return Result.Success();
    }
}
