using Microsoft.Maui.Layouts;

namespace AutoElite.Mobile.Controls;

/// <summary>
/// The buttons of a choice between views, side by side in a <c>SegmentBar</c>: of equal width when each label fits in an
/// equal share, else each as wide as its label and the space left shared between them, so that a long label such as
/// «К подтверждению · 1» is not cut on a phone beside a short one.
/// </summary>
public sealed class SegmentRow : Layout
{
    /// <summary>Identifies the <see cref="Spacing"/> property.</summary>
    public static readonly BindableProperty SpacingProperty = BindableProperty.Create(
        nameof(Spacing), typeof(double), typeof(SegmentRow), 4d, propertyChanged: OnLayoutChanged);

    /// <summary>Gets or sets the space between the buttons.</summary>
    public double Spacing
    {
        get => (double)GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    /// <inheritdoc />
    protected override ILayoutManager CreateLayoutManager() => new Manager(this);

    private static void OnLayoutChanged(BindableObject bindable, object oldValue, object newValue) =>
        ((IView)bindable).InvalidateMeasure();

    private sealed class Manager(SegmentRow row) : LayoutManager(row)
    {
        public override Size Measure(double widthConstraint, double heightConstraint)
        {
            var children = Visible();
            var natural = children.Select(child => child.Measure(double.PositiveInfinity, heightConstraint)).ToList();
            var height = natural.Count == 0 ? 0 : natural.Max(size => size.Height);
            var width = double.IsFinite(widthConstraint)
                ? widthConstraint
                : natural.Sum(size => size.Width) + (Math.Max(0, natural.Count - 1) * row.Spacing);
            var widths = WidthsOf(natural.Select(size => size.Width).ToList(), width);
            for (var index = 0; index < children.Count; index++)
                children[index].Measure(widths[index], height);

            return new Size(width + row.Padding.HorizontalThickness, height + row.Padding.VerticalThickness);
        }

        public override Size ArrangeChildren(Rect bounds)
        {
            var children = Visible();
            var width = Math.Max(0, bounds.Width - row.Padding.HorizontalThickness);
            var height = Math.Max(0, bounds.Height - row.Padding.VerticalThickness);
            var natural = children.Select(child => child.DesiredSize.Width).ToList();
            var widths = WidthsOf(natural, width);
            var left = bounds.Left + row.Padding.Left;
            for (var index = 0; index < children.Count; index++)
            {
                children[index].Arrange(new Rect(left, bounds.Top + row.Padding.Top, widths[index], height));
                left += widths[index] + row.Spacing;
            }

            return bounds.Size;
        }

        private List<IView> Visible() => [.. row.Cast<IView>().Where(child => child.Visibility != Visibility.Collapsed)];

        // Equal shares when every label fits in one; else each its own width and an equal part of what is left, or, when
        // even the labels do not fit, shares in proportion to them.
        private List<double> WidthsOf(List<double> natural, double width)
        {
            if (natural.Count == 0)
                return [];

            var room = Math.Max(0, width - (row.Spacing * (natural.Count - 1)));
            var share = room / natural.Count;
            if (natural.All(size => size <= share))
                return [.. natural.Select(_ => share)];

            var total = natural.Sum();
            if (total >= room)
                return [.. natural.Select(size => total > 0 ? room * size / total : share)];

            var extra = (room - total) / natural.Count;

            return [.. natural.Select(size => size + extra)];
        }
    }
}
