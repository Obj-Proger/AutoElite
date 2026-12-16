namespace AutoElite.Application.Lists.AddListItem;

/// <summary>Places the new item after the last one, unless another item already has its name.</summary>
internal sealed class AddListItemCommandHandler(IListItemRepository repository) : ICommandHandler<AddListItemCommand, Guid>
{
    /// <inheritdoc />
    public async Task<Result<Guid>> Handle(AddListItemCommand command, CancellationToken cancellationToken)
    {
        var items = await repository.GetListAsync(command.List, cancellationToken);
        if (ListItemNames.IsTaken(items, command.Name!))
            return Result.Failure<Guid>(ApplicationErrors.Lists.NameTaken);

        var sortOrder = items.Count == 0 ? 1 : items.Max(item => item.SortOrder) + 1;
        var itemResult = ListItem.Create(command.List, command.Name, sortOrder);
        if (itemResult.IsFailure)
            return Result.Failure<Guid>(itemResult.Error);

        repository.Add(itemResult.Value);

        return itemResult.Value.Id;
    }
}
