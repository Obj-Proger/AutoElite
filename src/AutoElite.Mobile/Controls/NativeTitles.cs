#if WINDOWS
using Microsoft.Maui.Handlers;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using TextBlock = Microsoft.UI.Xaml.Controls.TextBlock;
#endif

namespace AutoElite.Mobile.Controls;

/// <summary>
/// Ends a page title too long for the bar with an ellipsis. The bar of Windows cut such a title in the middle of a word,
/// as the long name of a group chat on a narrow window; Android ends it with an ellipsis itself.
/// </summary>
internal static class NativeTitles
{
    /// <summary>Changes the handler of the bar; called once, when the application is built.</summary>
    public static void EndWithEllipsis()
    {
#if WINDOWS
        ToolbarHandler.Mapper.AppendToMapping(nameof(NativeTitles), (handler, toolbar) =>
        {
            var bar = handler.PlatformView;
            Trim(bar, toolbar.Title);
            bar.Loaded += (_, _) => Trim(bar, toolbar.Title);
        });
#endif
    }

#if WINDOWS
    // The title is the text block named title in the template of the bar, or else the one that shows the title; any
    // other text block is left as it is.
    private static void Trim(FrameworkElement bar, string? text)
    {
        var title = bar.FindName("title") as TextBlock
            ?? Find(bar, element => element is TextBlock { Text: var shown } && !string.IsNullOrEmpty(text) && shown == text) as TextBlock;
        if (title is null)
            return;

        title.TextWrapping = TextWrapping.NoWrap;
        title.TextTrimming = TextTrimming.CharacterEllipsis;
    }

    private static DependencyObject? Find(DependencyObject parent, Func<DependencyObject, bool> matches)
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);
            if (matches(child))
                return child;

            if (Find(child, matches) is { } found)
                return found;
        }

        return null;
    }
#endif
}
