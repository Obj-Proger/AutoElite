using AutoElite.Mobile.Pages;
using AutoElite.Mobile.Theming;
using Microsoft.Maui.Controls.Shapes;

namespace AutoElite.Mobile.Controls;

/// <summary>
/// The look of a lesson in the schedule, the same in the list and in the grid of hours: a raised surface with a light bar
/// at its left for driving and a quiet one for theory, a warning bar for an exam; gold for a lesson that waits to be
/// recorded, dimmed once it is over and recorded, and a dashed gold frame for a free window.
/// </summary>
internal static class LessonBlock
{
    private const double BarWidth = 4;
    private const double DoneOpacity = 0.55;

    /// <summary>Puts the content of a lesson on its block.</summary>
    /// <param name="entry">The lesson.</param>
    /// <param name="content">The texts of the lesson.</param>
    /// <param name="padding">The space around them.</param>
    /// <param name="radius">The radius of the corners.</param>
    /// <returns>The block.</returns>
    public static Border Of(ScheduleEntry entry, View content, Thickness padding, double radius)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(content);
        var block = new Border { StrokeShape = new RoundRectangle { CornerRadius = radius }, Padding = 0 };
        if (entry.Category == ScheduleCategory.Free)
        {
            block.BackgroundColor = Colors.Transparent;
            block.Stroke = AppPalette.ColorOf("HighlightBorder");
            block.StrokeThickness = 1;
            block.StrokeDashArray = [4, 3];
            block.Padding = padding;
            block.Content = content;

            return block;
        }

        block.BackgroundColor = AppPalette.ColorOf(BackgroundOf(entry));
        block.StrokeThickness = 0;
        block.Opacity = entry.IsDone ? DoneOpacity : 1;
        var row = new Grid { ColumnDefinitions = [new ColumnDefinition(new GridLength(BarWidth)), new ColumnDefinition(GridLength.Star)] };
        row.Add(new BoxView { Color = AppPalette.ColorOf(BarOf(entry)) }, 0, 0);
        row.Add(new ContentView { Padding = padding, Content = content }, 1, 0);
        block.Content = row;

        return block;
    }

    /// <summary>Gives the colour of the title of a lesson.</summary>
    /// <param name="entry">The lesson.</param>
    /// <returns>The colour.</returns>
    public static Color TitleColorOf(ScheduleEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        return AppPalette.ColorOf(entry.Category switch
        {
            ScheduleCategory.Free => "AccentText",
            ScheduleCategory.Inactive => "TextMuted",
            _ => "Text"
        });
    }

    private static string BackgroundOf(ScheduleEntry entry) =>
        entry.AwaitsRecord ? "Highlight"
        : entry.Category is ScheduleCategory.Driving && !entry.IsDone ? "SurfaceRaised"
        : "Surface";

    private static string BarOf(ScheduleEntry entry) => entry.Category switch
    {
        _ when entry.AwaitsRecord => "Accent",
        ScheduleCategory.Inactive => "Danger",
        ScheduleCategory.Exam => "Warning",
        ScheduleCategory.Driving => "TextSecondary",
        _ => "TextMuted"
    };
}
