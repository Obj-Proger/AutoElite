using AutoElite.Client.Api;
using AutoElite.Client.Api.Models;

namespace AutoElite.Web.Lists;

/// <summary>Reads the items of the school's lists that the staff choose from, such as the sources of leads.</summary>
internal static class SchoolLists
{
    /// <summary>Loads the items of a list in its order, named in the language of the user.</summary>
    /// <param name="api">The client of the API.</param>
    /// <param name="list">The list.</param>
    /// <returns>
    /// Every item, hidden ones too: a filter still offers them, while a form for a new record leaves them out with
    /// <see cref="Offered"/>.
    /// </returns>
    public static async Task<List<ListItemOption>> OptionsAsync(this AutoEliteApiClient api, SchoolList list) =>
        await api.Api.V1.Lists[list.ToString()].OptionsPath.GetAsync() ?? [];

    /// <summary>Leaves out the hidden items, which are no longer offered for new records.</summary>
    /// <param name="options">The items of a list.</param>
    /// <param name="keep">An item to keep even if it is hidden, such as the one a record already has.</param>
    public static List<ListItemOption> Offered(this IEnumerable<ListItemOption> options, Guid? keep = null) =>
        [.. options.Where(option => option.IsHidden != true || option.Id == keep)];
}
