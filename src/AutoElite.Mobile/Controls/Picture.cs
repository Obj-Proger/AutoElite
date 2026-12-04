using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Layouts;

namespace AutoElite.Mobile.Controls;

/// <summary>
/// A picture shown whole, such as the illustration of a question or a photo in a chat: it takes the size of the picture
/// scaled to fit the width it is given and <see cref="MaxPictureHeight"/>, with rounded corners. The size is read from the
/// picture itself (see <see cref="PictureSize"/>), so the box is never taller or wider than the picture: an image
/// limited by its height alone is laid out at its own height on some platforms, and the frame around it cuts it.
/// </summary>
public sealed class Picture : Layout
{
    /// <summary>Identifies the <see cref="Data"/> property.</summary>
    public static readonly BindableProperty DataProperty = BindableProperty.Create(
        nameof(Data), typeof(byte[]), typeof(Picture), propertyChanged: OnDataChanged);

    /// <summary>Identifies the <see cref="FilePath"/> property.</summary>
    public static readonly BindableProperty FilePathProperty = BindableProperty.Create(
        nameof(FilePath), typeof(string), typeof(Picture), propertyChanged: OnFilePathChanged);

    /// <summary>Identifies the <see cref="MaxPictureHeight"/> property.</summary>
    public static readonly BindableProperty MaxPictureHeightProperty = BindableProperty.Create(
        nameof(MaxPictureHeight), typeof(double), typeof(Picture), 280d, propertyChanged: OnLayoutChanged);

    /// <summary>Identifies the <see cref="MaxPictureWidth"/> property.</summary>
    public static readonly BindableProperty MaxPictureWidthProperty = BindableProperty.Create(
        nameof(MaxPictureWidth), typeof(double), typeof(Picture), double.PositiveInfinity, propertyChanged: OnLayoutChanged);

    // The shape of a picture whose size could not be read, that of most illustrations.
    private const double DefaultRatio = 16d / 10d;

    private readonly Image _image = new() { Aspect = Aspect.AspectFill };
    private readonly Border _frame;
    private double _ratio = DefaultRatio;

    /// <summary>Initializes a new instance of the <see cref="Picture"/> class.</summary>
    public Picture()
    {
        _frame = new Border
        {
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(12) },
            Padding = 0,
            Content = _image
        };
        _frame.SetDynamicResource(BackgroundColorProperty, "SurfaceRaised");
        Add(_frame);
        IsVisible = false;
    }

    /// <summary>Gets or sets the bytes of the picture, such as those downloaded from the API.</summary>
    public byte[]? Data
    {
        get => (byte[]?)GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }

    /// <summary>Gets or sets the path of the file of the picture on the device, such as a downloaded attachment.</summary>
    public string? FilePath
    {
        get => (string?)GetValue(FilePathProperty);
        set => SetValue(FilePathProperty, value);
    }

    /// <summary>Gets or sets the tallest the picture is shown.</summary>
    public double MaxPictureHeight
    {
        get => (double)GetValue(MaxPictureHeightProperty);
        set => SetValue(MaxPictureHeightProperty, value);
    }

    /// <summary>Gets or sets the widest the picture is shown, however wide its place.</summary>
    public double MaxPictureWidth
    {
        get => (double)GetValue(MaxPictureWidthProperty);
        set => SetValue(MaxPictureWidthProperty, value);
    }

    /// <inheritdoc />
    protected override ILayoutManager CreateLayoutManager() => new Manager(this);

    private static void OnDataChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var picture = (Picture)bindable;
        if (newValue is byte[] bytes)
        {
            picture.Show(PictureSize.Of(bytes), ImageSource.FromStream(() => new MemoryStream(bytes)));
        }
        else if (picture.FilePath is null)
        {
            picture.Show(null, null);
        }
    }

    private static void OnFilePathChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var picture = (Picture)bindable;
        if (newValue is string { Length: > 0 } path)
        {
            picture.Show(PictureSize.OfFile(path), ImageSource.FromFile(path));
        }
        else if (picture.Data is null)
        {
            picture.Show(null, null);
        }
    }

    private static void OnLayoutChanged(BindableObject bindable, object oldValue, object newValue) =>
        ((IView)bindable).InvalidateMeasure();

    private void Show((int Width, int Height)? size, ImageSource? source)
    {
        _ratio = size is { } known ? (double)known.Width / known.Height : DefaultRatio;
        _image.Source = source;
        IsVisible = source is not null;
        ((IView)this).InvalidateMeasure();
    }

    // The size of the picture in a place of the given width: the whole width, unless that would make it too tall or wider
    // than its limit.
    private Size SizeIn(double width)
    {
        var fitted = Math.Min(double.IsFinite(width) ? width : MaxPictureWidth, MaxPictureWidth);
        if (!double.IsFinite(fitted))
            fitted = MaxPictureHeight * _ratio;

        var picturedWidth = Math.Min(fitted, MaxPictureHeight * _ratio);

        return new Size(picturedWidth, picturedWidth / _ratio);
    }

    private sealed class Manager(Picture picture) : LayoutManager(picture)
    {
        public override Size Measure(double widthConstraint, double heightConstraint)
        {
            var size = picture.SizeIn(widthConstraint);
            ((IView)picture._frame).Measure(size.Width, size.Height);

            return size;
        }

        public override Size ArrangeChildren(Rect bounds)
        {
            var size = picture.SizeIn(bounds.Width);
            ((IView)picture._frame).Arrange(new Rect(bounds.X, bounds.Y, size.Width, size.Height));

            return bounds.Size;
        }
    }
}
