using AutoElite.Application.Common.Localization;

namespace AutoElite.Application.Lists;

/// <summary>Checks that the names of a list stay unique, in every supported language.</summary>
internal static class ListItemNames
{
    /// <summary>
    /// Checks whether another item of the list is called <paramref name="name"/>, by the name the school gave or the
    /// translated name of a built-in item in any supported language, regardless of case.
    /// </summary>
    /// <param name="items">The items of the list.</param>
    /// <param name="name">The name to check.</param>
    /// <param name="exceptItemId">The item being renamed, which may keep its own name.</param>
    public static bool IsTaken(IEnumerable<ListItem> items, string name, Guid? exceptItemId = null)
    {
        var wanted = name.Trim();

        return items
            .Where(item => item.Id != exceptItemId)
            .SelectMany(Names)
            .Any(existing => string.Equals(existing, wanted, StringComparison.OrdinalIgnoreCase));
    }

    private static IEnumerable<string> Names(ListItem item)
    {
        if (item.CustomName is not null)
            yield return item.CustomName;

        if (!item.IsBuiltIn)
            yield break;

        var builtIn = new ListItemName(item.List, item.Code, null);
        foreach (var culture in SupportedLanguages.Cultures)
            yield return builtIn.In(culture);
    }
}
