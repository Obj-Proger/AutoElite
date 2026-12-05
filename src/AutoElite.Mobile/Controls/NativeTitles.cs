#if WINDOWS
using Microsoft.Maui.Handlers;
using Microsoft.UI.Xaml;
using Border = Microsoft.UI.Xaml.Controls.Border;
using Grid = Microsoft.UI.Xaml.Controls.Grid;
using GridLength = Microsoft.UI.Xaml.GridLength;
using GridUnitType = Microsoft.UI.Xaml.GridUnitType;
using TextBlock = Microsoft.UI.Xaml.Controls.TextBlock;
#endif

namespace AutoElite.Mobile.Controls;

/// <summary>
/// Ends a page title too long for the bar with an ellipsis. The bar of Windows puts its title in a column as wide as
/// the text asks for, so a long title, as the name of a group chat on a narrow window, was cut in the middle of a word
/// by the edge of the bar; Android ends it with an ellipsis itself.
/// </summary>
internal static class NativeTitles
{
    /// <summary>Changes the handler of the bar; called once, when the application is built.</summary>
    public static void EndWithEllipsis()
    {
#if WINDOWS
        ToolbarHandler.Mapper.AppendToMapping(nameof(NativeTitles), (handler, _) =>
        {
            var bar = handler.PlatformView;
            Fit(bar);
            bar.Loaded += (_, _) => Fit(bar);
        });
#endif
    }

#if WINDOWS
    // The column of the title takes the room the bar leaves beside its buttons, and the title ends with an ellipsis
    // where it does not fit; the bar shows no view of its own in place of a title in this application.
    private static void Fit(FrameworkElement bar)
    {
        if (bar.FindName("title") is not TextBlock { Parent: Border { Parent: Grid row } border } title)
            return;

        var column = Grid.GetColumn(border);
        if (column >= row.ColumnDefinitions.Count)
            return;

        for (var index = column + 1; index < row.ColumnDefinitions.Count; index++)
            row.ColumnDefinitions[index].Width = GridLength.Auto;

        row.ColumnDefinitions[column].Width = new GridLength(1, GridUnitType.Star);
        title.TextTrimming = TextTrimming.CharacterEllipsis;
    }
#endif
}
