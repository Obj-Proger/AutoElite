namespace AutoElite.Application.Lists.ShowListItem;

/// <summary>Shows the item again.</summary>
internal sealed class ShowListItemCommandHandler(IListItemRepository repository) : ICommandHandler<ShowListItemCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(ShowListItemCommand command, CancellationToken cancellationToken)
    {
        var itemResult = await repository.LoadAsync(command.List, command.ItemId, cancellationToken);
        if (itemResult.IsFailure)
            return itemResult;

        itemResult.Value.Show();

        return Result.Success();
    }
}
