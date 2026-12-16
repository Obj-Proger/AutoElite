using AutoElite.Domain.Enums;

namespace AutoElite.Domain.Entities;

/// <summary>
/// An item of one of the school's lists (<see cref="SchoolList"/>): a built-in item, named by the translation of its
/// code until the school renames it, or one the school added in its own words.
/// </summary>
/// <remarks>
/// An item that records refer to can only be hidden, so that the records keep their meaning; a hidden item is not
/// offered for new records. A system item cannot be hidden or deleted. Names are unique within a list regardless of
/// case, which the application checks.
/// </remarks>
public sealed class ListItem : AuditableEntity
{
    /// <summary>The longest name.</summary>
    public const int MaxNameLength = 100;

    /// <summary>The longest code of a built-in item.</summary>
    public const int MaxCodeLength = 64;

    /// <summary>Gets the list the item belongs to.</summary>
    public SchoolList List { get; private set; }

    /// <summary>Gets the code of a built-in item, or <see langword="null"/> for an item the school added.</summary>
    public string? Code { get; private set; }

    /// <summary>
    /// Gets the name the school gave the item, or <see langword="null"/> for a built-in item that keeps its translated
    /// name.
    /// </summary>
    public string? CustomName { get; private set; }

    /// <summary>Gets the position of the item in its list; lower comes first.</summary>
    public int SortOrder { get; private set; }

    /// <summary>Gets a value indicating whether the system needs the item, so that it cannot be hidden or deleted.</summary>
    public bool IsSystem { get; private set; }

    /// <summary>Gets a value indicating whether the item is no longer offered for new records.</summary>
    public bool IsHidden { get; private set; }

    /// <summary>Gets a value indicating whether the item is one every school starts with.</summary>
    public bool IsBuiltIn => Code is not null;

    private ListItem(Guid id, SchoolList list, string? code, string? customName, int sortOrder, bool isSystem) : base(id)
    {
        List = list;
        Code = code;
        CustomName = customName;
        SortOrder = sortOrder;
        IsSystem = isSystem;
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private ListItem()
    {
    }

    /// <summary>Creates a built-in item; the database migration creates the same rows for every school.</summary>
    /// <param name="builtIn">The built-in item.</param>
    public static ListItem FromBuiltIn(BuiltInListItem builtIn)
    {
        ArgumentNullException.ThrowIfNull(builtIn);

        return new ListItem(builtIn.Id, builtIn.List, builtIn.Code, null, builtIn.SortOrder, builtIn.IsSystem);
    }

    /// <summary>Adds an item in the school's own words.</summary>
    /// <param name="list">The list.</param>
    /// <param name="name">The name. Required.</param>
    /// <param name="sortOrder">The position in the list, usually after the last item.</param>
    /// <returns>The item, or a failure if the list is not defined or the name is empty or too long.</returns>
    public static Result<ListItem> Create(SchoolList list, string? name, int sortOrder)
    {
        var listResult = Guard.DefinedEnum(list, DomainErrors.ListItem.ListNotDefined);
        if (listResult.IsFailure)
            return Result.Failure<ListItem>(listResult.Error);

        var nameResult = Guard.RequiredText(name, MaxNameLength, DomainErrors.ListItem.NameEmpty, DomainErrors.ListItem.NameTooLong);
        if (nameResult.IsFailure)
            return Result.Failure<ListItem>(nameResult.Error);

        return new ListItem(Guid.CreateVersion7(), list, null, nameResult.Value, sortOrder, isSystem: false);
    }

    /// <summary>
    /// Renames the item. A built-in item given no name returns to its translated name; an item the school added needs one.
    /// </summary>
    /// <param name="name">The new name.</param>
    /// <returns>Success, or a failure if the name is too long, or empty for an item the school added.</returns>
    public Result Rename(string? name)
    {
        if (IsBuiltIn && string.IsNullOrWhiteSpace(name))
        {
            CustomName = null;
            return Result.Success();
        }

        var nameResult = Guard.RequiredText(name, MaxNameLength, DomainErrors.ListItem.NameEmpty, DomainErrors.ListItem.NameTooLong);
        if (nameResult.IsFailure)
            return Result.Failure(nameResult.Error);

        CustomName = nameResult.Value;

        return Result.Success();
    }

    /// <summary>Stops offering the item for new records; the records that refer to it keep it.</summary>
    /// <returns>Success, or a failure for a system item.</returns>
    public Result Hide()
    {
        if (IsSystem)
            return Result.Failure(DomainErrors.ListItem.SystemItem);

        IsHidden = true;

        return Result.Success();
    }

    /// <summary>Offers the item for new records again.</summary>
    public void Show() => IsHidden = false;

    /// <summary>Moves the item to a position in its list.</summary>
    /// <param name="sortOrder">The new position; lower comes first.</param>
    public void MoveTo(int sortOrder) => SortOrder = sortOrder;

    /// <summary>Checks whether the item can be chosen for a new record of a list.</summary>
    /// <param name="list">The list the record needs an item of.</param>
    /// <param name="wrongListError">The error for an item of another list.</param>
    /// <param name="hiddenError">The error for a hidden item.</param>
    /// <returns>Success, or the matching failure.</returns>
    public Result CanBeChosenFor(SchoolList list, Error wrongListError, Error hiddenError)
    {
        if (List != list)
            return Result.Failure(wrongListError);

        return IsHidden ? Result.Failure(hiddenError) : Result.Success();
    }
}
