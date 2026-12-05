namespace AutoElite.Mobile.Controls;

/// <summary>
/// An editor as tall as its text at the width it is given. An editor that grows with its text measures itself again
/// only when the text changes, so on a window made narrower its wrapped lines were cut, and on one made wider a gap was
/// left under them; this one measures itself again whenever its width changes.
/// </summary>
public sealed class GrowingEditor : Editor
{
    private double _measuredWidth = -1;

    /// <summary>Initializes a new instance of the <see cref="GrowingEditor"/> class.</summary>
    public GrowingEditor() => AutoSize = EditorAutoSizeOption.TextChanges;

    /// <inheritdoc />
    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);

        // Only a new width: the height it then takes allocates the same width again and ends there.
        if (width <= 0 || Math.Abs(width - _measuredWidth) < 0.5)
            return;

        var first = _measuredWidth < 0;
        _measuredWidth = width;
        if (!first)
            ((IView)this).InvalidateMeasure();
    }
}
