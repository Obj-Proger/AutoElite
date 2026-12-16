namespace AutoElite.Application.Lists.HideListItem;

/// <summary>Hides the item unless the system needs it.</summary>
internal sealed class HideListItemCommandHandler(IListItemRepository repository) : ICommandHandler<HideListItemCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(HideListItemCommand command, CancellationToken cancellationToken)
    {
        var itemResult = await repository.LoadAsync(command.List, command.ItemId, cancellationToken);

        return itemResult.IsFailure ? itemResult : itemResult.Value.Hide();
    }
}
