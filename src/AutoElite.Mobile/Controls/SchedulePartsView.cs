using AutoElite.Mobile.Pages;
using AutoElite.Mobile.Theming;
using Microsoft.Maui.Controls.Shapes;

namespace AutoElite.Mobile.Controls;

/// <summary>
/// The parts of a payment schedule one under another, divided by lines: a dot of the color of the part, filled when it
/// is paid or overdue and hollow when it is ahead, the number of the part over when it is due, and its amount at the
/// end; an overdue part says so in red. It hides without parts.
/// </summary>
public sealed class SchedulePartsView : VerticalStackLayout
{
    /// <summary>Identifies the <see cref="Parts"/> property.</summary>
    public static readonly BindableProperty PartsProperty = BindableProperty.Create(
        nameof(Parts), typeof(IReadOnlyList<SchedulePartEntry>), typeof(SchedulePartsView), propertyChanged: OnPartsChanged);

    /// <summary>Initializes a new instance of the <see cref="SchedulePartsView"/> class.</summary>
    public SchedulePartsView()
    {
        IsVisible = false;
        AppPalette.Follow(this, Build);
    }

    /// <summary>Gets or sets the parts, in the order they are due.</summary>
    public IReadOnlyList<SchedulePartEntry>? Parts
    {
        get => (IReadOnlyList<SchedulePartEntry>?)GetValue(PartsProperty);
        set => SetValue(PartsProperty, value);
    }

    private static void OnPartsChanged(BindableObject bindable, object oldValue, object newValue) => ((SchedulePartsView)bindable).Build();

    private void Build()
    {
        Children.Clear();
        var parts = Parts ?? [];
        IsVisible = parts.Count > 0;
        for (var index = 0; index < parts.Count; index++)
        {
            if (index > 0)
            {
                var line = new BoxView { HeightRequest = 1 };
                line.SetDynamicResource(BoxView.ColorProperty, "Border");
                Children.Add(line);
            }

            Children.Add(RowOf(parts[index]));
        }
    }

    private static Grid RowOf(SchedulePartEntry part)
    {
        var row = new Grid
        {
            Padding = new Thickness(0, 10),
            ColumnSpacing = 12,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };
        var color = AppPalette.ColorOf(ToneColors.FillOf(part.Tone));
        var dot = new Ellipse
        {
            WidthRequest = 12,
            HeightRequest = 12,
            StrokeThickness = 1.5,
            Stroke = color,
            Fill = part.Tone == StatusTone.Neutral ? Colors.Transparent : color,
            VerticalOptions = LayoutOptions.Center
        };
        var title = new Label { FontSize = 15, Text = part.Title };
        title.SetDynamicResource(Label.TextColorProperty, "Text");
        var caption = new Label { FontSize = 13, Text = part.Caption };
        caption.SetDynamicResource(Label.TextColorProperty, part.Tone == StatusTone.Danger ? "Danger" : "TextMuted");
        var amount = new Label { FontFamily = "TextSemiBold", FontSize = 15, Text = part.Amount, VerticalOptions = LayoutOptions.Center };
        amount.SetDynamicResource(Label.TextColorProperty, "Text");
        row.Add(dot, 0, 0);
        row.Add(new VerticalStackLayout { Spacing = 2, Children = { title, caption } }, 1, 0);
        row.Add(amount, 2, 0);
        SemanticProperties.SetDescription(row, $"{part.Title}, {part.Caption}, {part.Amount}");

        return row;
    }
}
