using Microsoft.Maui.Layouts;

namespace AutoElite.Mobile.Controls;

/// <summary>
/// Cards of the same kind, such as the leads or the contracts, in as many columns of equal width as fit, each at least
/// <see cref="MinItemWidth"/> wide and at most <see cref="MaxColumns"/>: one column on a phone, a grid on a wide window.
/// There are never more columns than cards, so that a lone card takes the whole width, unless
/// <see cref="KeepsColumns"/> keeps the grids of a list of days alike; a row is as tall as its tallest
/// card.
/// </summary>
public sealed class AdaptiveGrid : Layout
{
    /// <summary>Identifies the <see cref="MinItemWidth"/> property.</summary>
    public static readonly BindableProperty MinItemWidthProperty = BindableProperty.Create(
        nameof(MinItemWidth), typeof(double), typeof(AdaptiveGrid), 340d, propertyChanged: OnLayoutChanged);

    /// <summary>Identifies the <see cref="MaxColumns"/> property.</summary>
    public static readonly BindableProperty MaxColumnsProperty = BindableProperty.Create(
        nameof(MaxColumns), typeof(int), typeof(AdaptiveGrid), 3, propertyChanged: OnLayoutChanged);

    /// <summary>Identifies the <see cref="Spacing"/> property.</summary>
    public static readonly BindableProperty SpacingProperty = BindableProperty.Create(
        nameof(Spacing), typeof(double), typeof(AdaptiveGrid), 10d, propertyChanged: OnLayoutChanged);

    /// <summary>Identifies the <see cref="FillsLastRow"/> property.</summary>
    public static readonly BindableProperty FillsLastRowProperty = BindableProperty.Create(
        nameof(FillsLastRow), typeof(bool), typeof(AdaptiveGrid), false, propertyChanged: OnLayoutChanged);

    /// <summary>Identifies the <see cref="KeepsColumns"/> property.</summary>
    public static readonly BindableProperty KeepsColumnsProperty = BindableProperty.Create(
        nameof(KeepsColumns), typeof(bool), typeof(AdaptiveGrid), false, propertyChanged: OnLayoutChanged);

    /// <summary>
    /// Gets or sets a value indicating whether there are as many columns as fit even when the cards are fewer, so that
    /// a day with one window looks like the days around it.
    /// </summary>
    public bool KeepsColumns
    {
        get => (bool)GetValue(KeepsColumnsProperty);
        set => SetValue(KeepsColumnsProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the cards of a last row that is not full share its width, so that figures
    /// such as two tiles and a third under them leave no gap beside the third; a list of cards keeps them of one width.
    /// </summary>
    public bool FillsLastRow
    {
        get => (bool)GetValue(FillsLastRowProperty);
        set => SetValue(FillsLastRowProperty, value);
    }

    /// <summary>Gets or sets the narrowest a card may be before the grid takes a column fewer.</summary>
    public double MinItemWidth
    {
        get => (double)GetValue(MinItemWidthProperty);
        set => SetValue(MinItemWidthProperty, value);
    }

    /// <summary>Gets or sets the most columns the grid takes, however wide the window.</summary>
    public int MaxColumns
    {
        get => (int)GetValue(MaxColumnsProperty);
        set => SetValue(MaxColumnsProperty, value);
    }

    /// <summary>Gets or sets the space between the cards, across and down.</summary>
    public double Spacing
    {
        get => (double)GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    /// <inheritdoc />
    protected override ILayoutManager CreateLayoutManager() => new Manager(this);

    private static void OnLayoutChanged(BindableObject bindable, object oldValue, object newValue) =>
        ((IView)bindable).InvalidateMeasure();

    private sealed class Manager(AdaptiveGrid grid) : LayoutManager(grid)
    {
        public override Size Measure(double widthConstraint, double heightConstraint)
        {
            var padding = grid.Padding;
            var width = double.IsFinite(widthConstraint)
                ? Math.Max(0, widthConstraint - padding.HorizontalThickness)
                : grid.MinItemWidth;
            var (columns, columnWidth) = ColumnsOf(width);
            var height = 0d;
            var rows = 0;
            foreach (var row in Rows(columns))
            {
                var cardWidth = WidthOf(row, columns, columnWidth, width);
                height += row.Max(child => child.Measure(cardWidth, double.PositiveInfinity).Height);
                rows++;
            }

            height += Math.Max(0, rows - 1) * grid.Spacing;

            return new Size(width + padding.HorizontalThickness, height + padding.VerticalThickness);
        }

        public override Size ArrangeChildren(Rect bounds)
        {
            var padding = grid.Padding;
            var width = Math.Max(0, bounds.Width - padding.HorizontalThickness);
            var (columns, columnWidth) = ColumnsOf(width);
            var top = bounds.Top + padding.Top;
            foreach (var row in Rows(columns))
            {
                var height = row.Max(child => child.DesiredSize.Height);
                var cardWidth = WidthOf(row, columns, columnWidth, width);
                for (var index = 0; index < row.Count; index++)
                {
                    var left = bounds.Left + padding.Left + (index * (cardWidth + grid.Spacing));
                    row[index].Arrange(new Rect(left, top, cardWidth, height));
                }

                top += height + grid.Spacing;
            }

            return bounds.Size;
        }

        private (int Columns, double Width) ColumnsOf(double width)
        {
            var spacing = grid.Spacing;
            var columns = (int)Math.Floor((width + spacing) / (Math.Max(1, grid.MinItemWidth) + spacing));
            var cards = grid.Count(child => child.Visibility != Visibility.Collapsed);
            columns = Math.Clamp(columns, 1, Math.Max(1, grid.KeepsColumns ? grid.MaxColumns : Math.Min(grid.MaxColumns, cards)));

            return (columns, Math.Max(0, (width - ((columns - 1) * spacing)) / columns));
        }

        // The width of the cards of a row: a column's, or a share of the whole width for a last row that is not full.
        private double WidthOf(List<IView> row, int columns, double columnWidth, double width) =>
            grid.FillsLastRow && row.Count < columns
                ? Math.Max(0, (width - ((row.Count - 1) * grid.Spacing)) / row.Count)
                : columnWidth;

        private IEnumerable<List<IView>> Rows(int columns) =>
            grid.Where(child => child.Visibility != Visibility.Collapsed).Chunk(columns).Select(row => row.ToList());
    }
}
